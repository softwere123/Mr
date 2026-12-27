# MR Wwise 레퍼런스

검색어 — 젤다처럼, 젤다, 왕국의 눈물, Zelda, TotK, Tunes of the Kingdom

“젤다처럼” 요청을 받으면 장면과 가장 가까운 항목의 타임스탬프와 MR 적용안을 함께 제시한다. 타임스탬프는 전달받은 발표 요약을 기준으로 한다.

| 장면 또는 설계 | 발표 구간 | MR 적용 후보 |
|---|---|---|
| 물리·기획 연계 | [21:19](https://www.youtube.com/watch?v=N-dPDsLTrTE&t=1279s), [23:39](https://www.youtube.com/watch?v=N-dPDsLTrTE&t=1419s) | 부력·저항을 공통 물리 규칙으로 적용한 사례. Unity가 오디오에 재질·속도·접촉 정보를 제공하는 설계에 참고한다. |
| 가상 물체의 거리감 | [42:22](https://www.youtube.com/watch?v=N-dPDsLTrTE&t=2542s), [46:11](https://www.youtube.com/watch?v=N-dPDsLTrTE&t=2771s) | 거리·방향에 따른 음량·음색과 근거리/원거리 변형 크로스페이드. Wwise 3D Positioning, Attenuation의 Volume/LPF 커브를 검토한다. 발표의 공기 흡수는 공기 중 사례이며 수중 필터는 구역 연출에 맞춰 조정한다. |
| 벽·문·재질이 있는 공간 | [50:41](https://www.youtube.com/watch?v=N-dPDsLTrTE&t=3041s) | 반사·잔향과 장애물에 따른 전달 경로를 검토한다. 구역별 Aux Send/리버브와 필요시 Rooms/Portals 또는 차폐 처리를 고려한다. |
| 소리별 가청 거리 | [53:37](https://www.youtube.com/watch?v=N-dPDsLTrTE&t=3217s) | 소리 종류마다 목표 가청 거리를 정해 비교한다. |
| 손으로 물체를 움직이거나 물에 닿는 장면 | [56:23](https://www.youtube.com/watch?v=N-dPDsLTrTE&t=3383s) | 움직임·크기·재질에 따라 소리를 조합한다. Unity 물리 이벤트 → Wwise Event, 재질 → Switch, 속도·충돌 강도 → RTPC를 검토한다. 물 접촉·물체 이동·기포는 장면에 맞는 자체 음원을 사용한다. |

MR에서는 가상 물체의 위치와 손 상호작용음을 우선 검토한다. 수중 구역에는 필터와 잔향 후보를 함께 검토한다. 적용 및 Unity 검증은 후속 작업에서 추적한다.

출처 — 전달받은 요약과 Nintendo GDC 2024 발표. [GDC 공식 영상](https://www.youtube.com/watch?v=N-dPDsLTrTE) · [GDC Vault](https://gdcvault.com/play/1034667/Tunes-of-the-Kingdom-Evolving)
## Wwise 작업 기준과 성능 검증

- 모든 Wwise 작업과 “젤다처럼” 적용안은 요구한 청감이 나오는 최소 구성부터 검토한다. 기존 Event·음원·버스와 관련 자료·측정 결과를 재사용하고, 필요한 음성만 재생하며 단순 감쇠·필터부터 적용한다.
- 추가 레이어·리버브·공간 처리는 청감 개선이 확인되는 경우에 한해 검토한다.
- 실제 변경 시 대상 기기의 같은 장면과 재현 조건에서 변경 전후를 비교한다. 일반 조건과 최악 조건에서 Wwise Profiler로 CPU·메모리·동시 발음 수를 확인한다. 스트리밍을 변경했다면 I/O도 비교한다.
- 결과는 **측정값 / 판정 / 미측정 항목**으로 짧게 기록한다. 측정값에는 비교 조건과 변경 전후 값을 남긴다. 대상 기기에서 확인하지 못한 항목은 **미검증**으로 표시한다.
