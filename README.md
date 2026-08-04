# 우리 공지 모니터

회사 공지 데이터를 25~35초의 무작위 간격으로 확인하고, 변경 사항을 항상 위 작은 창과 큰 알림으로 보여주는 Windows 프로그램입니다.

## 자동 업데이트

- 프로그램 시작 시 최신 정식 GitHub Release를 확인합니다.
- 실행 중에는 6시간마다 새 버전을 확인합니다.
- 새 버전의 EXE와 SHA-256 파일을 내려받아 무결성과 내부 버전을 모두 확인합니다.
- 다운로드가 끝나면 응원 문구 줄에 업데이트 안내가 나타납니다.
- 안내줄을 클릭하면 기존 실행 파일을 안전하게 교체하고 프로그램을 다시 실행합니다.

## 자동 배포

`main` 브랜치의 `src/WooriNoticeMonitor.cs`가 변경되면 GitHub Actions가 다음 패치 버전을 자동으로 계산합니다. 이후 Windows EXE를 빌드하고 SHA-256 검증 파일과 함께 새 GitHub Release로 배포합니다.

워크플로의 `Run workflow` 버튼으로도 같은 배포를 수동 실행할 수 있습니다.

## 로컬 빌드

이 프로젝트는 별도 설치가 필요 없는 Windows 기본 .NET Framework C# 컴파일러를 사용합니다. GitHub Actions의 `.github/workflows/release.yml`에 전체 빌드 명령이 들어 있습니다.
