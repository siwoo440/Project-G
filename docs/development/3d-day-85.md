---
# 3D 85일차 시나리오 실행 코드 대조

---
## 기준

- 원격 `main`은 80일차 `dff2c43`이다. Draft PR #1의 머리는 `d811fd7`이며 두 코드의 공통 기준은 65일차 `a4a202b`다.
- PR은 102개 파일을 변경했다. `main`의 66~80일차 변경과 겹치는 런타임은 13개이며 그중 6개 파일에 Git 병합 충돌이 확인됐다. PR을 검증 사본에서 기능별로 확인하고, 출격·정산에 필요한 변경을 후속 일차에 반영한다.
- `D:\Project-G`의 통합 대상 C# 13개와 주요 씬 4개가 줄바꿈을 제외하고 원격 기준과 일치한다. 사용자 재질 `ThreatEmber.mat`와 `ProjectSettings.asset`의 차이를 확인했다. 기존 작업 폴더의 로컬 변경도 보존 대상으로 기록했다.

---
## 보존과 통합 경계

| 대상 | 현재 기능과 후속 통합 |
| --- | --- |
| `FlightEnemy`, `FlightThreatPool`, `FlightThreatBolt` | 기존 마물 연출, 적탄 대비·물리 판정을 유지한다. 별도 스토리 조우의 유한 출현, 예약과 안전 퇴각 경로를 연결한다. `FlightEnemy`와 `FlightThreatPool`은 충돌 파일이다. |
| `FlightEnemyEncounter`, `FlightEnhancements`, `FlightExperience`, `FlightPilotVitals`, `FlightSkillController` | 1장 시험 출격, F4~F6, 탐험의 임시 성장, 실제 피격·그레이즈·스킬 증거를 유지한다. 스토리 조우가 준비된 경우 시도·장면의 증거와 보상을 귀속한다. `FlightEnemyEncounter`는 충돌 파일이다. |
| `FlightProgressStore` | 기존 저장 형태, 성취 증거, 1장 해금, 정산·제작 보상과 중단 복구를 보존한다. 시나리오의 안전 체크포인트와 영수증을 신설하고 구버전의 완료 기록에 없는 장면 증거와 출격 영수증은 생성하지 않는다. 충돌 파일이다. |
| `FlightPauseMenu`, `FlightSortieBriefing`, `FlightSortieOutcome`, `FlightSortieResult` | 음량·접근성, 기존 브리핑, 결과·재출격 및 추가 모드를 유지한다. 스토리 임무가 선택됐을 때 같은 임무와 해당 안전 시점으로 돌아오는 흐름을 추가한다. `FlightSortieOutcome`과 `FlightSortieResult`는 충돌 파일이다. |

---
## 다음 구현 및 검증

- 실제 `D:\Project-G`에서 Unity `6000.3.21f1` 배치 PlayMode 207개가 통과했다. 새 시나리오 코드를 반영하기 전의 결과다.
- 86일차는 원문 카탈로그·독립 규칙을 먼저 검증한다. 87일차는 저장과 영수증, 88일차는 제작 도구와 실제 출격 연결을 검증한다. 제작 도구의 참조 타입 때문에 일부 구성의 Unity 검증이 함께 필요하면 해당 일차에 범위를 기록한다.
- 기존 제1장 해금, 구버전 저장, 중단 복구·중복 방지, F4~F6, 접근성 및 로컬 과제는 대상 회귀로 삼는다. 장면 제작은 실제 관측·도착·안전 확인을 연결하고 명단·보호 반경 누락 상태는 준비 중으로 유지한다.
- 구현 일차와 합격 기준은 [85~108일차 기획안](../superpowers/plans/2026-11-29-story-implementation-roadmap.md)에 정리했다. [Draft PR #1](https://github.com/siwoo440/Project-G/pull/1)
