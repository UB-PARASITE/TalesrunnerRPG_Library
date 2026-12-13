# CenterImage 패치

repo 루트에 그대로 덮어쓰기: `story_scripts.json`, `center_images.json`(신규), `tools/build_tree.py`.
`story_tree.json` / `index.html` / `audio_names.json` 은 변경 없음(수정하지 않았음).

## 새 스텝 (story_scripts.json)
| 스텝 | 의미 | 개수 |
|---|---|---|
| `["CI", 이름, 페이드초]` | 중앙 이미지 표시. 파일: `CenterImage/<이름>.png` | 139 |
| `["CX", 페이드초]` | 중앙 이미지 숨김 | 119 |
| `["CQ", 지속초]` | 화면 흔들림(Quake) | 6 |
| `["CR", 각도, 지연초]` | 이미지 회전 (dialogId 59: 45° → 0°) | 2 |

이름 매칭은 대소문자 무시(`C7_02_shoes` ↔ `C7_02_Shoes.png`). 매칭 결과는 `center_images.json`.
