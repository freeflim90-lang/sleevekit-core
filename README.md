# SleeveKit.Core

Revit 비의존 **MEP 슬리브/개구부 크기 산정 로직** 라이브러리 (C#, netstandard2.0).
A Revit-independent C# library for sizing MEP wall/floor penetration sleeves and openings.

BIM/MEP 실무에서 반복되는 "관통부 슬리브 규격 결정" 계산을 Revit API 없이 재사용·테스트할 수 있도록 분리한 순수 로직입니다.
Revit 애드인(Revit API 레이어)은 이 저장소에 포함되어 있지 않습니다.

## 포함 기능

- **원형(배관)**: 필요 개구 = 외경 + (보온 포함 시 2×보온 두께) + 2×여유치 → KS D 3507 시리즈에서 내경 ≥ 필요 개구인 최소 호칭경 선정. 시리즈를 초과하면 사각 개구로 대체하고 경고.
- **원형(덕트)**: 직경 + 2×덕트 여유치.
- **사각(각덕트/트레이)**: (외형 + 2×여유치)를 설정한 올림 단위로 반올림.
- **슬리브 길이**: 벽 = 벽 두께 / 바닥 = 슬래브 두께 + 상부 돌출 + 하부 돌출 (비대칭 시 배치 중심 보정).
- 개구부 형상 계산(`OpeningGeometry`), 설정 직렬화(`SleeveSettings`, `SettingsStore`).

## 구성

```
SleeveKit.Core/        순수 로직 (netstandard2.0)
SleeveKit.Core.Tests/  xUnit 테스트 (net8.0)
```

## 빌드 / 테스트

```
dotnet test SleeveKit.Core.Tests
```

## 상태

초기 공개 단계의 소규모 프로젝트입니다. 외부 기여자와 사용 이력은 아직 없습니다. 이슈와 PR을 환영합니다.

## 라이선스

MIT — `LICENSE` 참고.
