import argparse  # CLI 인수 정의
import csv  # 프레임 원본과 요약 처리
from hashlib import new as new_hash, sha256  # 커밋과 산출물의 무결성
import json  # 실행 근거 기록
import os  # 하위 프로세스의 격리 설정
from pathlib import Path, PurePosixPath  # 입력·출력 경로 처리
import re  # Unity 버전 및 로그 표식
import struct  # Windows x64 EXE 헤더 검사
import subprocess  # Git·Unity·플레이어 직접 실행
import sys  # 실패 종료 상태
import tempfile  # 짧은 고유 프로젝트 경로
import time  # 기동·단계별 제한 시간
from uuid import uuid4  # 증거 폴더 고유 이름
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo  # 원본 바이트의 스냅샷 압축

PARTS = ("Assets", "Packages", "ProjectSettings")  # Unity 복원에 필요한 커밋 구성
SCRIPTS = Path(__file__).resolve().parent  # 검증 코드와 CLI 위치
CHUNK = 1 << 20  # 대용량 바이너리의 읽기 단위
FATAL = re.compile(r"Fatal error|Crash!!!|Could not allocate memory|Unhandled Exception", re.IGNORECASE)  # 중대한 플레이어 시작 실패


def require(valid, message):  # 조건 실패를 명확하게 전달
    if not valid:  # 진행할 수 없는 입력이나 결과 확인
        raise RuntimeError(message)  # CLI의 정확한 실패 메시지


def write_json(path, values):  # 증거 파일을 UTF-8로 저장
    path.write_text(json.dumps(values, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")  # 사람이 읽을 수 있는 JSON


def file_hash(path):  # 하나의 SHA-256 계산
    digest = sha256()  # 빈 해시 상태
    with path.open("rb") as stream:  # 바이너리 데이터 읽기
        for block in iter(lambda: stream.read(CHUNK), b""):  # 소유 메모리 제한
            digest.update(block)  # 읽은 바이트 추가
    return digest.hexdigest()  # 소문자 16진수 결과


def fresh_run(root):  # 기존 실행을 덮지 않는 증거 위치
    path = root.resolve() / ("pg80-" + uuid4().hex[:12])  # 짧은 고유 실행 이름
    path.mkdir(parents=True)  # 모든 새 단계 로그의 공통 위치
    print(path, flush=True)  # 실패 시에도 이미 만든 증거 위치 표시
    return path  # 고유 실행 증거 폴더


def git(repo, *args):  # 저장소를 읽기 전용 CLI로 조회
    return subprocess.run(["git", "-C", str(repo), *args], capture_output=True, check=True).stdout  # 바이너리 결과와 실패 확인


def unpack_committed(repo, requested, stage, evidence):  # 커밋에서 프로젝트의 세 부분만 복원
    commit = git(repo, "rev-parse", "--verify", "--end-of-options", requested + "^{commit}").decode("ascii").strip()  # 커밋 해시 고정
    algorithm = git(repo, "rev-parse", "--show-object-format").decode("ascii").strip()  # SHA-1 또는 SHA-256 저장소 구분
    entries = git(repo, "ls-tree", "-rz", "--full-tree", commit, "--", *PARTS).split(b"\0")  # NUL 구분 트리 목록
    expected = {}  # 각 파일의 Git 객체 ID
    names = set()  # Windows의 대소문자 경로 충돌 확인
    for line in filter(None, entries):  # 커밋의 트리 항목 순회
        identity, path = line.split(b"\t", 1)  # 모드 및 객체 ID에서 경로 분리
        mode, kind, object_id = identity.decode("ascii").split()  # 파일 종류와 객체 ID
        name = path.decode("utf-8")  # 명확한 Unity 에셋 이름
        parts = name.split("/")  # 실제 경로 요소 검사
        require(kind == "blob" and mode in ("100644", "100755"), f"Unsupported committed entry: {name}")  # 링크 및 서브모듈의 혼입 방지
        forbid = ("", ".", "..")  # 정상 상대 경로가 아닌 요소
        require(parts[0] in PARTS and not any(part in forbid for part in parts) and not any(char in name for char in "\\:"), f"Invalid archive path: {name}")  # 경로의 구성 범위 확인
        require(name.casefold() not in names, f"Windows path collision: {name}")  # 경로 이름 충돌 확인
        names.add(name.casefold())  # 다음 항목 중복 확인 준비
        expected[name] = (mode, object_id)  # 트리 원본 모드와 해시 저장
    require({name.split("/")[0] for name in expected} == set(PARTS), "Commit is missing Unity project directories")  # 세 구성 모두 존재 확인
    archive = evidence / "committed-source.zip"  # 실제 사용한 커밋 스냅샷
    files = []  # 프로젝트 원본 해시 매니페스트
    batch = subprocess.Popen(["git", "-C", str(repo), "cat-file", "--batch"], stdin=subprocess.PIPE, stdout=subprocess.PIPE)  # 줄바꿈 치환 없는 Git 원본 객체 요청
    try:  # Git 하위 명령의 정상 또는 오류 종료 처리
        with ZipFile(archive, "x") as snapshot:  # 원본과 같은 바이트의 새 ZIP 만들기
            for name, (mode, object_id) in expected.items():  # 각 추적 파일의 원본 객체
                batch.stdin.write((object_id + "\n").encode("ascii"))  # 경로 대신 확정한 객체 ID 요청
                batch.stdin.flush()  # Git 객체 응답 시작
                header = batch.stdout.readline().decode("ascii").split()  # 객체의 해시 종류 길이
                require(len(header) == 3 and header[:2] == [object_id, "blob"], f"Git blob missing: {name}")  # 저장소 객체 종류와 ID 확인
                size = int(header[2])  # 원본 객체의 정확한 바이트 크기
                files.append(write_blob(batch.stdout, snapshot, stage, name, mode, object_id, size, algorithm))  # 동일 바이트와 체크섬 저장
                require(batch.stdout.read(1) == b"\n", f"Invalid Git batch boundary: {name}")  # 다음 객체의 경계 확인
        batch.stdin.close()  # 모든 객체를 처리한 뒤 입력 종료
        require(batch.wait(timeout=10) == 0, "Git could not complete raw object export")  # Git 종료 코드까지 확인
    finally:  # 중간 바이트 오류 시에도 Git 읽기 프로세스 종료
        if batch.poll() is None:  # 이번 실행의 Git 프로세스 확인
            batch.kill()  # 실패한 객체 읽기 작업 정리
            batch.wait(timeout=10)  # 핸들이 닫힌 것을 확인
        batch.stdin.close()  # 단계 종료 후 입출력 핸들 정리
        batch.stdout.close()  # 단계 종료 후 입출력 핸들 정리
    version_text = (stage / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8-sig")  # 이 커밋이 요구하는 편집기
    required = re.search(r"^m_EditorVersion:\s*(\S+)", version_text, re.MULTILINE)  # Unity 에디터 버전 문자열
    require(required is not None, "Missing Unity editor version")  # 불명확한 편집기로 실행 방지
    write_json(evidence / "source-manifest.json", {"commit": commit, "unity": required[1], "archive_sha256": file_hash(archive), "files": files})  # 커밋과 원본 파일 증거
    return commit, required[1]  # 고정한 커밋과 Unity 버전


def write_blob(source, snapshot, stage, name, mode, object_id, size, algorithm):  # 작업 복사본과 ZIP에 하나의 실제 Git 파일 작성
    target = stage.joinpath(*PurePosixPath(name).parts)  # 격리 프로젝트 안의 안전한 경로
    target.parent.mkdir(parents=True, exist_ok=True)  # 에셋에 필요한 부모 폴더
    object_hash = new_hash(algorithm)  # Git 객체 ID 검증자
    object_hash.update(f"blob {size}\0".encode("ascii"))  # Git 블롭 헤더
    digest = sha256()  # 별도 SHA-256 파일 확인자
    info = ZipInfo(name)  # 재현 가능한 기본 시각의 ZIP 항목
    info.compress_type = ZIP_DEFLATED  # 설치에 필요한 보통 ZIP 압축
    info.create_system = 3  # Git 모드의 Unix 형식 저장
    info.external_attr = int(mode, 8) << 16  # 추적한 실행 비트와 파일 모드
    info.file_size = size  # 큰 객체에 필요한 ZIP 크기
    remaining = size  # 바이트 읽기와 객체 사이 경계 관리
    with snapshot.open(info, "w", force_zip64=size >= (1 << 31)) as zipped, target.open("xb") as destination:  # 기존 파일을 덮지 않는 두 출력
        while remaining > 0:  # 큰 바이너리를 지정한 객체 크기까지만 읽기
            block = source.read(min(CHUNK, remaining))  # 다음 객체의 머리 글자 보존
            require(bool(block), f"Git blob truncated: {name}")  # 빠진 객체 데이터 감지
            remaining -= len(block)  # 객체의 남은 데이터 확인
            object_hash.update(block)  # 커밋 원본 확인
            digest.update(block)  # 독립 파일 SHA-256
            destination.write(block)  # 실제 Unity 작업 복사본
            zipped.write(block)  # 같은 바이트의 보존 ZIP
    require(object_hash.hexdigest() == object_id, f"Exported bytes differ from committed blob: {name}")  # 치환·누락·손상 검증
    return {"path": name, "bytes": size, "sha256": digest.hexdigest()}  # 파일별 무결성 근거


def process_env(extra):  # 기존 검증 환경 키와 분리한 하위 프로세스
    env = {key: value for key, value in os.environ.items() if not key.upper().startswith("PROJECTG_")}  # 이전 시험 변수가 남아도 새 실행은 독립
    env.update(extra)  # 이 단계가 실제로 사용하는 값만 주입
    return env  # 부모 환경은 그대로 유지


def launch(args, cwd, env):  # 셸 개입 없이 백그라운드 실행
    startup = subprocess.STARTUPINFO()  # Windows 가시 창 설정
    startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW  # 실행 시 창 상태 지정
    startup.wShowWindow = subprocess.SW_HIDE  # 자동 검증 프로그램을 숨김
    return subprocess.Popen([str(arg) for arg in args], cwd=cwd, env=process_env(env), startupinfo=startup, creationflags=subprocess.CREATE_NO_WINDOW)  # 자동 인수 이스케이프


def finish(process, timeout):  # 종료 코드를 제한 시간 안에 확인
    try:  # 정상 종료 대기 시작
        return process.wait(timeout=timeout)  # 실제 프로세스 반환 코드
    except subprocess.TimeoutExpired as error:  # 제한 시간을 넘긴 실행
        process.kill()  # 이 스크립트가 시작한 프로세스만 중단
        process.wait(timeout=10)  # 프로세스 핸들 종료 확인
        raise RuntimeError(f"Process timed out after {timeout}s") from error  # 명확한 자동 실행 실패


def verify_player(exe):  # 실제 Windows x64 플레이어 조합 확인
    require(exe.is_file() and (exe.parent / "UnityPlayer.dll").is_file() and exe.with_name(exe.stem + "_Data").is_dir(), f"Incomplete Windows player: {exe}")  # 플레이어와 데이터 동반
    with exe.open("rb") as stream:  # PE 헤더 읽기
        require(stream.read(2) == b"MZ", f"Invalid PE file: {exe}")  # DOS 헤더 확인
        stream.seek(60)  # PE 포인터의 고정 위치
        pointer = stream.read(4)  # 실제 PE 위치를 가리키는 네 바이트
        require(len(pointer) == 4, f"Missing PE pointer: {exe}")  # 축약한 파일인지 확인
        offset = struct.unpack("<I", pointer)[0]  # 실제 PE 시작 오프셋
        stream.seek(offset)  # COFF 파일 서명 위치
        require(stream.read(6) == b"PE\0\0\x64\x86", f"Player is not AMD64 PE: {exe}")  # Windows x64의 기계 형식


def load_log(path):  # 프로세스 로그의 안전한 읽기
    return path.read_text(encoding="utf-8-sig", errors="replace") if path.is_file() else ""  # 파일 생성 전에는 빈 문자열


def emit_hashes(build, evidence, exact_commit, report):  # 패키지 전체와 각 파일의 무결성 출력
    files = []  # 산출물 검사 결과 목록
    for path in sorted(build.rglob("*")):  # Windows 빌드 전체 파일 순회
        if path.is_file():  # 디렉터리 대신 실제 파일만 기록
            files.append({"path": path.relative_to(build).as_posix(), "bytes": path.stat().st_size, "sha256": file_hash(path)})  # 파일별 빌드 지문
    manifest = {"commit": exact_commit, "build": report, "files": files}  # 릴리스 또는 시험 빌드의 고정 명세
    if not report["probe"]:  # 배포용 플레이어에만 압축 산출물 생성
        manifest["release_zip"] = package_release(build, evidence, files)  # 배포 ZIP 해시와 파일 수 확인
    write_json(evidence / "artifact-manifest.json", manifest)  # 파일과 배포 ZIP의 실제 해시 기록


def package_release(build, evidence, files):  # Unity의 배포용 파일을 하나의 ZIP으로 제공
    archive = evidence / "Project-G-Windows-x64.zip"  # 사용자에게 전달할 배포 ZIP
    endings = ("_burstdebuginformation_donotship", "_backupthisfolder_butdontshipitwithyourgame")  # Unity가 배포하지 않도록 명시한 폴더 이름
    confirmed = [entry for entry in files if not PurePosixPath(entry["path"]).parts[0].casefold().endswith(endings)]  # 배포 ZIP에 담을 실제 파일만 선택
    with ZipFile(archive, "x", compression=ZIP_DEFLATED, compresslevel=6) as output:  # 기존 배포 ZIP을 덮지 않음
        for entry in confirmed:  # 배포 데이터·DLL·EXE 보존
            output.write(build / entry["path"], arcname=entry["path"])  # 루트에 실행 파일이 보이는 구조
    with ZipFile(archive) as output:  # 만든 ZIP을 새로 읽어 바이트 검증
        require(set(output.namelist()) == {entry["path"] for entry in confirmed}, "Release zip file list differs from its manifest")  # 누락 및 불필요한 파일 확인
        for entry in confirmed:  # ZIP 안의 실제 바이트 해시 대조
            digest = sha256()  # 포함된 파일의 새로운 해시
            with output.open(entry["path"]) as stream:  # ZIP에서 해당 파일을 읽음
                for block in iter(lambda: stream.read(CHUNK), b""):  # 대용량 파일의 분할 확인
                    digest.update(block)  # 압축 해제한 원본 바이트 누적
            require(digest.hexdigest() == entry["sha256"], f"Release zip byte mismatch: {entry['path']}")  # 빌드 산출물과 같은 파일 확인
    return {"path": archive.name, "bytes": archive.stat().st_size, "entries": len(confirmed), "sha256": file_hash(archive)}  # 확인된 배포 ZIP 지문


def build(args):  # 커밋 복원과 배포용 Unity 호출
    repo = Path(git(args.repo.resolve(), "rev-parse", "--show-toplevel").decode("utf-8").strip()).resolve()  # 실제 Git 작업 트리 확인
    stage_root = (args.staging_root or Path(tempfile.gettempdir())).resolve()  # 프로젝트 스냅샷을 보관할 별도 루트
    require(not args.output.resolve().is_relative_to(repo) and not stage_root.is_relative_to(repo), "Output and staging must be outside the source checkout")  # 원본 작업 트리에 빌드나 로그 저장 방지
    evidence = fresh_run(args.output)  # 빌드 로그 및 자료 폴더
    stage = Path(tempfile.mkdtemp(prefix="pg80-", dir=stage_root)).resolve()  # 작업 트리와 분리된 새 Unity 프로젝트
    commit, version = unpack_committed(repo, args.commit, stage, evidence)  # 커밋 바이트 확인
    write_json(evidence / "staging.json", {"project": str(stage), "commit": commit, "kind": args.kind})  # 실제 복사본 위치 추적
    if args.prepare_only:  # Unity 호출 없이 Git 복원 검증만 할 때
        return  # 복원한 프로젝트와 해시 목록 제공
    unity = args.unity.resolve() if args.unity else Path(os.environ.get("ProgramFiles", r"C:\Program Files")) / "Unity/Hub/Editor" / version / "Editor/Unity.exe"  # 커밋 요구 버전 우선
    require(unity.is_file(), f"Unity executable not found: {unity}")  # 설치 여부 확인
    editor = stage / "Assets/Editor/ProjectGDay80"  # Editor 전용 진입점 위치
    editor.mkdir(parents=True)  # 기존 커밋과 파일 경로 충돌 방지
    (editor / "ProjectGDay80Build.cs").write_bytes((SCRIPTS / "Day80Build.cs").read_bytes())  # 플레이어에는 컴파일되지 않는 빌드 도구
    (stage / ".projectg-day80-staging").write_text(commit, encoding="ascii")  # 원본 프로젝트 실행 차단용 표식
    if args.kind == "probe":  # 계측 요청이 명시된 복사본만 런타임 추가
        probe = stage / "Assets/ProjectGDay80Probe"  # 별도 시험 코드 위치
        probe.mkdir()  # 기존 제품 코드와 경로 충돌 방지
        (probe / "ProjectGDay80Probe.cs").write_bytes((SCRIPTS / "Day80Probe.cs").read_bytes())  # 시험 빌드에만 포함될 실행기
    binary = evidence / "player"  # 빌드 산출물 폴더
    binary.mkdir()  # 이전 릴리스와 공유하지 않는 폴더
    exe = binary / ("Project-G-Probe.exe" if args.kind == "probe" else "Project-G.exe")  # 구별 가능한 플레이어 이름
    summary = evidence / "unity-build-report.json"  # 빌드에서 직접 만드는 보고서
    log = evidence / "unity-build.log"  # 이 빌드의 독립 Unity 로그
    command = [unity, "-batchmode", "-nographics", "-quit", "-buildTarget", "Win64", "-projectPath", stage, "-executeMethod", "ProjectGDay80Build.Run", "-logFile", log]  # Windows x64 배치 인수
    env = {"PROJECTG_DAY80_EXE": str(exe), "PROJECTG_DAY80_BUILD_REPORT": str(summary), "PROJECTG_DAY80_BUILD_KIND": args.kind}  # 격리된 빌드의 출력 지정
    write_json(evidence / "build-command.json", {"argv": list(map(str, command)), "environment": env})  # 재현 가능한 실제 명령
    code = finish(launch(command, stage, env), args.timeout)  # 에디터 종료 상태 수신
    require(code == 0 and summary.is_file(), f"Unity did not produce a successful report (exit {code}); see {log}")  # 오래된 출력 판정 방지
    report = json.loads(summary.read_text(encoding="utf-8-sig"))  # Unity가 쓴 실제 결과
    require(report["result"] == "Succeeded" and report["version"] == version and report["errors"] == 0 and report["probe"] == (args.kind == "probe"), "Unity build result or edition did not match the request")  # 성공 조건 및 에디터 버전 확인
    verify_player(exe)  # 빌드 결과 구조 확인
    emit_hashes(binary, evidence, commit, report)  # 전체 빌드 해시 확인


def player_process(exe, folder, phase, save, width, height, gpu):  # 이번 플레이어 실행의 독립 프로세스
    log = folder / f"{phase}.log"  # 단계별 Unity 플레이어 로그
    result = folder / f"{phase}.json"  # 검증기에서 작성할 결과 위치
    env = {"PROJECTG_CAPTURE_NEW3D": "1", "PROJECTG_FLIGHT_PROGRESS_TEST": str(save), "PROJECTG_DAY80_PHASE": phase, "PROJECTG_DAY80_PLAYER_REPORT": str(result)}  # 외부 데이터 입력 및 상태 저장 분리
    command = [exe, "-batchmode", gpu, "-screen-fullscreen", "0", "-screen-width", str(width), "-screen-height", str(height), "-logFile", log]  # UI 입력 없는 독립 창 크기 설정
    write_json(folder / f"{phase}-command.json", {"argv": list(map(str, command)), "environment": env})  # 단계별 실제 실행 조건
    return launch(command, exe.parent, env), log, result  # 프로세스와 증거 파일 핸들


def wait_until(process, predicate, timeout):  # 제한 시간 내의 로그 또는 결과 파일 준비
    deadline = time.monotonic() + timeout  # 실제 벽시계 안전 한도
    while time.monotonic() < deadline and process.poll() is None:  # 아직 실행 중인 초기화 과정
        if predicate():  # 요구한 단계가 관측됨
            return True  # 마커가 생긴 시각까지 성공
        time.sleep(0.2)  # 로그 접근 충돌과 바쁜 대기 방지
    return bool(predicate())  # 종료 직전 기록한 최종 증거도 인정


def stock(args):  # 수정하지 않은 배포 EXE의 기본 기동
    exe = args.exe.resolve()  # 배포 후보 실행 파일
    verify_player(exe)  # 빌드 구조 사전 확인
    folder = fresh_run(args.output)  # 배포 스모크의 독립 결과
    process, log, _ = player_process(exe, folder, "stock", folder / "stock-progress.json", 1280, 720, "-nographics")  # 엔진 초기화 전용 무그래픽 실행
    try:  # 결과 관측과 프로세스 정리 보장
        initialized = wait_until(process, lambda: "- Loaded All Assemblies" in load_log(log) and "UnloadTime:" in load_log(log), args.timeout)  # 엔진 및 첫 자산 정리 로그 확인
        require(initialized and not FATAL.search(load_log(log)) and process.poll() in (None, 0), f"Stock boot evidence missing; see {log}")  # 정상 타이틀 추정 대신 관측한 마커만 확인
        write_json(folder / "stock-evidence.json", {"loaded_assemblies": True, "scene_cleanup_marker": True, "exe_sha256": file_hash(exe), "scope": "headless engine initialization only", "stopped_by_harness": process.poll() is None})  # 확인 가능한 엔진 기동만 기록
    finally:  # 별도 실행의 정리
        if process.poll() is None:  # 이 스크립트가 시작한 프로세스만 종료
            process.kill()  # 정상 종료 검증과 구분되는 정리
            process.wait(timeout=10)  # 생성 프로세스가 종료했는지 확인


def execute_phase(exe, folder, args, phase, save, size, gpu):  # 하나의 스모크 또는 측정 단계 실행
    process, log, report = player_process(exe, folder, phase, save, *size, gpu)  # 실제 Unity 검증의 별도 프로세스
    forced = phase == "seed"  # 출격이 디스크에 기록된 뒤 중단하는 단계
    try:  # 프로세스 정리 보장
        if forced:  # 중단 저장 시나리오
            require(wait_until(process, report.is_file, args.timeout), f"Pending sortie marker missing; see {log}")  # 적어도 한 번의 제품 출격 기록
            require(process.poll() is None and json.loads(report.read_text(encoding="utf-8-sig"))["passed"] and save.is_file(), "Expected live player with a persisted pending sortie")  # 조기 종료는 강제 종료 근거가 될 수 없음
            process.kill()  # 격리 기록을 남긴 검증 프로세스만 강제 종료
            code = process.wait(timeout=10)  # 다음 프로세스를 시작하기 전 파일 핸들 해제
        else:  # 정상 종료하는 타이틀 또는 성능 단계
            code = finish(process, args.timeout)  # 프로세스의 보고된 상태 수신
        require(report.is_file(), f"No stage report (exit {code}); see {log}")  # 빈 실행의 성공 처리 금지
        data = json.loads(report.read_text(encoding="utf-8-sig"))  # 런타임이 기록한 실제 관측
        data.update(process_exit_code=code, forced_termination=forced)  # 종료의 종류 별도 기록
        write_json(report, data)  # 플레이어 결과와 프로세스 증거 결합
        require(data["passed"] and (forced or code == 0) and not FATAL.search(load_log(log)), f"Stage {phase} failed (exit {code}): {data.get('error')}")  # 실패 또는 크래시를 성공으로 취급하지 않음
        return data  # 다음 단계에 사용할 실제 관측값
    finally:  # 시간 초과나 조기 오류에서도 별도 프로세스 정리
        if process.poll() is None:  # 살아 있는 이번 플레이어만 확인
            process.kill()  # 다른 플레이어 또는 Unity 작업에 영향 없음
            process.wait(timeout=10)  # 프로세스 핸들 정리 확인


def metric_summary(path):  # 프레임별 CSV의 값 및 누락 수 집계
    with path.open(encoding="utf-8-sig", newline="") as stream:  # 원래 기록한 CSV 읽기
        rows = list(csv.DictReader(stream))  # 프레임과 사용 가능한 열
    require(len(rows) == 180 and all(row["active_threats"] == row["created_threats"] == "128" for row in rows), f"Unverified frame count or threat load: {path}")  # 요구한 표본과 고정 부하 확인
    results = {}  # 항목별 수치 및 실제 표본 수
    for column in ("frame_ms", "cpu_ms", "gpu_ms", "gc_alloc_bytes", "unity_used_bytes"):  # Unity가 제공할 수 있는 항목
        values = sorted(float(row[column]) for row in rows if row[column])  # 계측 미지원인 빈 칸 제외
        if values:  # 유효한 열만 보간 계산
            metrics = {}  # 숫자 이름과 백분위 수치
            for label, portion in (("p50", 0.5), ("p95", 0.95), ("p99", 0.99)):  # 프레임 분포의 대표점
                rank = (len(values) - 1) * portion  # 정렬한 표본의 보간 위치
                floor = int(rank)  # 아래 표본의 슬롯
                metrics[label] = values[floor] + (values[min(floor + 1, len(values) - 1)] - values[floor]) * (rank - floor)  # 선형 백분위 계산
            results[column] = {"samples": len(values), **metrics}  # 실제로 보고된 표본과 수치
        else:  # 미지원 계측 열 표시
            results[column] = {"samples": 0, "p50": None, "p95": None, "p99": None}  # 확인할 수 없는 값은 null
    return results  # 결과 보고의 실제 통계


def probe(args):  # 검증용 플레이어의 저장 및 성능 작업
    exe = args.exe.resolve()  # 검증 플레이어 경로
    verify_player(exe)  # Windows x64 플레이어 구조
    manifest = exe.parent.parent / "artifact-manifest.json"  # 원래 빌드의 파일 해시 근거
    require(manifest.is_file(), "Probe requires a manifest from this build harness")  # 배포본으로 시험 단계를 실행하지 않음
    recorded = json.loads(manifest.read_text(encoding="utf-8"))  # 검증 빌드 산출물의 해시 목록
    actual_files = {path.relative_to(exe.parent).as_posix() for path in exe.parent.rglob("*") if path.is_file()}  # 실제 플레이어 폴더 및 파일
    require(recorded["build"]["probe"] and exe.name == "Project-G-Probe.exe" and actual_files == {entry["path"] for entry in recorded["files"]}, "Probe file list does not match its isolated build manifest")  # 파일명·누락·추가 검사
    require(all(file_hash(exe.parent / entry["path"]) == entry["sha256"] for entry in recorded["files"]), "Probe bytes do not match the isolated build manifest")  # 실행 전 파일 전체 해시 확인
    folder = fresh_run(args.output)  # 이 검증 실행의 별도 증거
    shared = folder / "recovery-progress.json"  # 세 프로세스 사이의 같은 저장
    headless = "-nographics"  # 기동 및 저장 검증은 GPU 필요 없음
    execute_phase(exe, folder, args, "boot", folder / "boot-progress.json", (1280, 720), headless)  # 첫 타이틀의 정상 종료 확인
    if args.scenario in ("recovery", "all"):  # 실제 제품 파일 형식으로 중단 복구
        execute_phase(exe, folder, args, "seed", shared, (1920, 1080), headless)  # 실제 첫 웨이브에서 기록 후 중단
        execute_phase(exe, folder, args, "recovery", shared, (1024, 768), headless)  # 타이틀의 자동 복구
        recovered_hash = file_hash(shared)  # 한 번 정산한 저장의 지문
        execute_phase(exe, folder, args, "recovery-repeat", shared, (1024, 768), headless)  # 동일 파일의 새 시작
        require(file_hash(shared) == recovered_hash, "Second restart changed the recovered save")  # 재지급 또는 재기록 검출
        write_json(folder / "recovery-identity.json", {"stable_second_restart_sha256": recovered_hash})  # 반복 시작의 불변 증거
    if args.scenario in ("perf", "all"):  # 같은 PC에서 GPU가 있는 프레임 성능 기록
        for run in range(1, args.repeats + 1):  # 각 회차는 새 플레이어 프로세스
            next_run = folder / f"perf-{run}"  # 실제 회차의 출력
            next_run.mkdir()  # 성능 로그가 다른 회차를 가리지 않음
            conditions = execute_phase(exe, next_run, args, "perf", next_run / "perf-progress.json", (args.width, args.height), "-force-" + args.api)  # 고정 렌더 조건
            require(conditions["graphics"].lower() == {"d3d11": "direct3d11", "d3d12": "direct3d12"}[args.api] and [conditions["width"], conditions["height"]] == [args.width, args.height] and conditions["vsync"] == 0 and conditions["targetFps"] == -1, "Measured graphics settings differ from the requested conditions")  # 관측값 기준으로만 수치 판정
            write_json(next_run / "metrics.json", metric_summary(next_run / "perf.csv"))  # 실제 프레임 요약


def cli():  # 사용자 명령 연결
    parser = argparse.ArgumentParser(description="Project G Windows isolated release and measurement harness")  # CLI 도움말 제목
    choices = parser.add_subparsers(dest="mode", required=True)  # 빌드와 실행 작업 분리
    prepare = choices.add_parser("build")  # 새 Unity 프로젝트에서 배포 또는 검증 빌드
    prepare.add_argument("--repo", type=Path, required=True)  # 읽기 전용 Git 저장소
    prepare.add_argument("--commit", required=True)  # 사용자가 지정한 커밋 또는 참조
    prepare.add_argument("--kind", choices=("release", "probe"), default="release")  # 릴리스와 검증 도구 분리
    prepare.add_argument("--unity", type=Path)  # 재현할 에디터 위치
    prepare.add_argument("--staging-root", type=Path)  # 짧은 별도 프로젝트를 놓을 폴더
    prepare.add_argument("--prepare-only", action="store_true")  # Unity 호출 없이 아카이브와 해시 검증
    prepare.set_defaults(handler=build, timeout_default=2700)  # 빌드의 단계 제한 시간
    smoke = choices.add_parser("stock-boot")  # 원본 릴리스 기동 로그만 검증
    smoke.add_argument("--exe", type=Path, required=True)  # 압축에서 풀어 둔 배포 EXE
    smoke.set_defaults(handler=stock, timeout_default=60)  # 엔진 시작의 제한 시간
    check = choices.add_parser("probe")  # 검증 전용 플레이어의 단계 테스트
    check.add_argument("--exe", type=Path, required=True)  # 위에서 만든 검증 빌드
    check.add_argument("--scenario", choices=("boot", "recovery", "perf", "all"), default="all")  # 원하는 검증 범위
    check.add_argument("--repeats", type=int, default=3)  # 성능 검증의 독립 실행 횟수
    check.add_argument("--width", type=int, default=1920)  # 성능 목표 너비
    check.add_argument("--height", type=int, default=1080)  # 성능 목표 높이
    check.add_argument("--api", choices=("d3d11", "d3d12"), default="d3d11")  # 현재 Windows 빌드의 Direct3D 기본값
    check.set_defaults(handler=probe, timeout_default=90)  # 플레이어 각 단계의 한도
    for operation in (prepare, smoke, check):  # 모든 단계에 고유 증거 위치 옵션
        operation.add_argument("--output", type=Path, required=True)  # 저장소와 분리된 증거 위치
        operation.add_argument("--timeout", type=int)  # 개별 실행의 제한 시간
    args = parser.parse_args()  # CLI 값 처리
    args.timeout = args.timeout_default if args.timeout is None else args.timeout  # 명령의 기본 제한 시간
    require(args.timeout > 0, "Timeout must be positive")  # 이미 지난 제한 시간 방지
    if args.mode == "probe":  # 측정용 인수 확인
        require(args.repeats > 0 and args.width > 0 and args.height > 0, "Repeats and resolution must be positive")  # 비어 있는 측정 실패를 막음
    args.handler(args)  # 고른 자동 단계 실행


if __name__ == "__main__":  # 직접 호출한 CLI만 실행
    try:  # 실패의 명확한 종료 코드
        cli()  # 요청한 작업 수행
    except (RuntimeError, OSError, ValueError, subprocess.SubprocessError) as error:  # 예상한 사용자 실행 오류
        print(f"FAIL: {error}", file=sys.stderr)  # 확인 가능한 실패 사유 전달
        sys.exit(1)  # 자동 호출자가 실패를 인식
