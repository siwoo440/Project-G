using UnityEngine; // 모델 관절의 위치와 회전

namespace ProjectG // 프로젝트 캐릭터 외형
{
    internal sealed class FlightCharacterRig // 프리팹과 씬에 편집 가능한 캐릭터 관절
    {
        private readonly Joint chest; // 호흡과 기울기의 몸통 축
        private readonly Joint head; // 시선과 고개 움직임
        private readonly Joint leftShoulder; // 왼팔의 어깨 축
        private readonly Joint rightShoulder; // 오른팔의 어깨 축
        private readonly Joint leftWrist; // 왼손의 조종 및 대화 축
        private readonly Joint rightWrist; // 오른손의 조종 및 대화 축
        private readonly Joint leftHip; // 왼쪽 골반 축
        private readonly Joint rightHip; // 오른쪽 골반 축
        private readonly Joint leftKnee; // 왼쪽 무릎 축
        private readonly Joint rightKnee; // 오른쪽 무릎 축
        private readonly Joint leftEye; // 깜빡임의 왼쪽 눈 축
        private readonly Joint rightEye; // 깜빡임의 오른쪽 눈 축
        private readonly Joint mouth; // 대사 출력의 입 축
        private readonly float phase; // 모델별 호흡과 깜빡임 시작점
        private float engagement; // 집중과 대화 자세의 부드러운 전환
        private float pronunciation; // 대사 발음의 열림 정도

        private readonly struct Joint // 모델에서 편집한 로컬 기본 자세
        {
            private readonly Transform target; // 씬이나 프리팹의 실제 관절
            private readonly Quaternion rotation; // 기본 회전 캐시
            private readonly Vector3 scale; // 기본 크기 캐시

            internal Joint(Transform target) // 첫 프레임 전에 편집 좌표 기록
            {
                this.target = target; // 찾은 실제 관절 저장
                rotation = target != null ? target.localRotation : Quaternion.identity; // 선택 장식의 기본 회전
                scale = target != null ? target.localScale : Vector3.one; // 선택 장식의 기본 크기
            }

            internal void Rotate(float pitch, float yaw, float roll) // 편집 자세에 각도 합성
            {
                if (target != null) // 해당 모델에 배치한 유효한 관절
                {
                    target.localRotation = rotation * Quaternion.Euler(pitch, yaw, roll); // 초기값 기준의 국소 회전
                }
            }

            internal void ScaleHeight(float height) // 눈과 입만 세로 방향으로 변형
            {
                if (target != null) // 해당 모델에 배치한 유효한 장식
                {
                    target.localScale = new Vector3(scale.x, scale.y * height, scale.z); // 양옆의 기본 크기 유지
                }
            }
        }

        internal FlightCharacterRig(Transform model, bool standing, float phase) // 모델의 관절을 한 번만 연결
        {
            this.phase = phase; // 모델의 움직임 시작점 기록
            chest = Find(model, "Chest"); // 옷과 어깨가 연결된 축
            string headPath = standing ? "Head" : "Chest/HeadJoint"; // 두 모델 종류의 편집 경로
            head = Find(model, headPath); // 얼굴과 머리 장식의 부착점
            string facePath = standing ? headPath + "/FaceDetails" : headPath; // 표정 장식의 실제 경로
            leftEye = Find(model, facePath + "/Eyes/LeftEye"); // 왼쪽 눈 전체의 축
            rightEye = Find(model, facePath + "/Eyes/RightEye"); // 오른쪽 눈 전체의 축
            mouth = Find(model, facePath + "/Mouth"); // 표정이 바뀌는 입 모델
            leftShoulder = Find(model, "Chest/LeftShoulderJoint"); // 몸통에 연결된 왼팔
            rightShoulder = Find(model, "Chest/RightShoulderJoint"); // 몸통에 연결된 오른팔
            leftWrist = Find(model, "Chest/LeftShoulderJoint/LeftWristJoint"); // 왼팔에 연결된 손
            rightWrist = Find(model, "Chest/RightShoulderJoint/RightWristJoint"); // 오른팔에 연결된 손
            leftHip = Find(model, "LeftHipJoint"); // 착석 조종사의 왼쪽 허벅지
            rightHip = Find(model, "RightHipJoint"); // 착석 조종사의 오른쪽 허벅지
            leftKnee = Find(model, "LeftHipJoint/LeftKneeJoint"); // 착석 조종사의 왼쪽 부츠
            rightKnee = Find(model, "RightHipJoint/RightKneeJoint"); // 착석 조종사의 오른쪽 부츠
        }

        internal void Fly(float clock, float blend, float bank, float incline, bool focused) // 착석 조종 중 관절 자세
        {
            engagement = Mathf.Lerp(engagement, focused ? 1f : 0f, blend); // 집중 입력의 부드러운 반영
            float breath = Mathf.Sin(clock * 2.6f + phase); // 조종사별 작은 호흡
            float steer = bank * .33f; // 비행 기울기를 따라가는 근육 자세
            chest.Rotate(incline * .25f + breath - 6f * engagement, -steer * .34f, steer * .20f); // 전방 조준과 상체 무게 이동
            head.Rotate(-incline * .42f + breath * .5f, -steer * .5f, -steer * .67f); // 비행 중 정면을 보는 고개
            leftShoulder.Rotate(-steer + breath - 4f * engagement, 0f, -steer * .25f); // 좌측 조종 손의 힘
            rightShoulder.Rotate(steer - breath - 4f * engagement, 0f, -steer * .25f); // 우측 조종 손의 힘
            leftWrist.Rotate(steer * .65f, 2f * engagement, -1f * engagement); // 조준 중 왼손 각도
            rightWrist.Rotate(-steer * .65f, -2f * engagement, 1f * engagement); // 조준 중 오른손 각도
            leftHip.Rotate(-incline * .2f, 0f, steer * .35f); // 회전 중 왼쪽 하중
            rightHip.Rotate(-incline * .2f, 0f, steer * .35f); // 회전 중 오른쪽 하중
            leftKnee.Rotate(-steer * .55f + breath * 1.15f, 0f, 0f); // 비행 자세에 맞는 왼쪽 발
            rightKnee.Rotate(steer * .55f - breath * 1.15f, 0f, 0f); // 비행 자세에 맞는 오른쪽 발
            Blink(clock); // 비행 중 눈 깜빡임
        }

        internal void Stand(float clock, float blend, float conversationAge, bool talking, bool speaking, FlightVillageService role) // 대기와 대화의 주민 자세
        {
            engagement = Mathf.Lerp(engagement, talking ? 1f : 0f, blend); // 대화 시작과 끝의 자세 보간
            pronunciation = Mathf.Lerp(pronunciation, speaking ? 1f : 0f, blend); // 타자 효과에 연결한 입 모양
            float breath = Mathf.Sin(clock * 2.35f + phase); // 주민별 호흡 주기
            float greet = Mathf.Sin(Mathf.Clamp01(conversationAge * 1.55f) * Mathf.PI) * engagement; // 대화를 열 때 한 번 나오는 인사
            float explain = Mathf.Sin(clock * 5f + phase) * pronunciation; // 대사 중 작은 설명 동작
            chest.Rotate(breath * 1.8f + greet * 2f, 0f, breath * .65f); // 발 위치를 둔 상체 움직임
            head.Rotate(2f * breath + 6f * greet + explain * 1.25f, breath * 1.35f, .7f * breath); // 짧은 고개 인사와 시선
            float market = role == FlightVillageService.Market ? greet : 0f; // 상점 주인의 왼손 인사
            float forge = role == FlightVillageService.Forge ? pronunciation : 0f; // 공방 담당자의 설명 손짓
            float guide = role == FlightVillageService.Sortie ? engagement : 0f; // 출격 안내원의 장부 들어 올림
            leftShoulder.Rotate(-24f * market - explain * 2.5f, -3f * market, 15f * market); // 상점에서 손바닥을 드는 동작
            leftWrist.Rotate(8f * market, 0f, 9f * market); // 손바닥 방향의 작은 보정
            rightShoulder.Rotate(-16f * forge - 11f * guide + explain * 5f, 4f * guide, -5f * forge); // 공방 설명과 장부 확인 자세
            rightWrist.Rotate(5f * forge, 0f, 7f * guide - 5f * explain); // 손짓 끝의 손목 움직임
            float syllable = .5f + .5f * Mathf.Sin(clock * 29f + phase); // 짧은 입 열림 주기
            mouth.ScaleHeight(1f + pronunciation * (1.25f + 2f * syllable)); // 대사가 표시되는 동안만 입 움직임
            Blink(clock); // 대기와 대화 양쪽의 눈 깜빡임
        }

        private void Blink(float clock) // 모델마다 다른 간격의 짧은 깜빡임
        {
            float cycle = Mathf.Repeat(clock + phase, 3.6f + phase * .11f); // 각 인물의 반복 간격
            float closure = Mathf.Clamp01(1f - Mathf.Abs(cycle - .09f) / .09f); // 닫혔다 열리는 삼각형 시간 곡선
            float height = 1f - closure * .89f; // 자연스럽게 남는 얇은 눈 선
            leftEye.ScaleHeight(height); // 왼쪽 눈의 독립 크기
            rightEye.ScaleHeight(height); // 오른쪽 눈의 독립 크기
        }

        private static Joint Find(Transform model, string path) // 에디터의 계층 경로 연결
        {
            return new Joint(model.Find(path)); // 존재하는 관절의 원래 자세 캐시
        }
    }
}
