---
# Windows x64 빌드 및 검증

Python 3.10 이상과 Git, 해당 커밋의 `ProjectVersion.txt`에 적힌 Unity 및 Windows Build Support를 사용한다. 아래 명령은 저장소 루트에서 실행한다. `--staging-root`에는 쓰기 가능한 짧은 별도 폴더를 지정한다. `--output`에는 저장소 바깥의 결과 폴더를 지정한다.

```powershell
python -B tools/windows-validation/day80_windows.py build --repo . --commit <SHA> --kind release --staging-root <격리경로> --output <결과경로>
python -B tools/windows-validation/day80_windows.py stock-boot --exe <릴리스경로>/player/Project-G.exe --output <결과경로>
python -B tools/windows-validation/day80_windows.py build --repo . --commit <SHA> --kind probe --staging-root <격리경로> --output <결과경로>
python -B tools/windows-validation/day80_windows.py probe --exe <검증경로>/player/Project-G-Probe.exe --scenario recovery --output <결과경로>
python -B tools/windows-validation/day80_windows.py probe --exe <검증경로>/player/Project-G-Probe.exe --scenario perf --width 1920 --height 1080 --api d3d11 --repeats 3 --output <결과경로>
```

Git 객체에서 `Assets`, `Packages`, `ProjectSettings`의 바이트를 직접 복원한다. 등록된 씬 순서, Unity 빌드 보고서, 파일별 SHA-256 및 검증한 배포 ZIP을 남긴다. `build`에 `--prepare-only`를 추가하면 Unity 실행 없이 원본의 복원과 해시만 점검한다.

`stock-boot`는 배포 EXE의 무그래픽 엔진 기동을 확인한다. 별도 검증 빌드는 타이틀 씬과 독립 저장을 사용하며 첫 웨이브에서 중단한 후 같은 저장을 두 번 열어 보상 1회와 파일 해시 보존을 확인한다. 성능 계측은 실전 카메라와 적탄 풀에서 128발로 60프레임을 준비한 후 회차별 180프레임을 기록한다. 요청한 해상도와 그래픽 API를 실제 값과 대조하고 지원하지 않는 카운터는 빈 칸으로 남긴다. 모든 실행은 CLI에서 이루어진다.

다른 PC에서 검증하는 경우 시스템 제원·드라이버·화면 모드·해상도를 기록하고 타이틀, 마을 재화·초상화, 본편, 자유 훈련, 보스 러시, 탐험의 글자·적탄 가독성과 로컬 저장·재출격을 점검한다. 이 절차와 합성 탄막 계측의 결과를 함께 비교한다.
