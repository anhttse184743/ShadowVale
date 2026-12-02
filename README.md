# Claude Skills — bộ skill của Thịnh

Bản sao các skill trong `%USERPROFILE%\.claude\skills` (chép ngày 2026-12-02).

## Cài trên máy khác

```powershell
git clone -b claude-skills --single-branch https://github.com/anhttse184743/ShadowVale.git "$env:USERPROFILE\.claude\skills-repo"
Copy-Item "$env:USERPROFILE\.claude\skills-repo\*" "$env:USERPROFILE\.claude\skills\" -Recurse -Force -Exclude .git,README.md
```

Mở lại Claude Code là skill hiện trong danh sách.

## Danh sách

| Skill | Nguồn |
|---|---|
| character-animation | tự viết (ShadowVale) + ghi chú học từ GameFactory-3A |
| truong-nhom-ai | tự viết (ShadowVale) |
| gemini-delegate | tự viết (ShadowVale) |
| grill-me, grilling | mattpocock/skills |
| find-skills | vercel-labs/skills |
| ad-creative, image, product-marketing, video | coreyhaines31/marketingskills |
| scroll-craft | nateherkai/scroll-craft |
| playwright-cli | microsoft/playwright-cli |
| last30days | mvanhorn/last30days-skill |

Mã commit gốc của các skill ngoài ghi trong `_SOURCES.txt`. Skill ngoài giữ nguyên giấy phép của repo gốc.
