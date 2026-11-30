# Kiem thu published content tu web vao Unity

Da doi chieu proposal, test Designer tren Render, publish QA #27 va xac minh Unity Editor Play Mode tai dung version/checksum. Sau khi quay video, Admin da rollback ve #23; game API tra lai dung tung byte bundle ban dau.

## Thay doi

- Bundle mapper giu consumables; medkit doc heal/use time da publish, bench facts va cooldown theo profile. Bundle cu khong co profile van dung gia tri local; heal 0 duoc ton trong.
- Noise cua M16 tra theo item dang cam, khong dung nham profile AK47.
- Cache/fallback hop le cho phep choi khi cap nhat loi hoac dang tai; van co trang thai retry.
- Test HTTP 409 duoc cap nhat theo `BackendOutcome.Rejected` cua client hien tai.
- Fixture video nam trong test assembly Map01, chi chay khi truyen `SVL_CONTENT_AUDIT_DIR`; comments moi dung tieng Viet khong dau.

## Ket qua

- 39/39 regression tests dat, 0 skipped: BackendContentTests, PublishedContentTests, PublishedConsumableGameplayTests va MapDifficultyTests.
- Video live PASS: cached baseline #23 -> tai #27 tu Render -> vao lai Map 1 -> do hitscan va heal thuc te.
- Damage AK47: 30 -> 37; target HP: 100 -> 70 va 100 -> 63.
- Magazine: 30 -> 28; reload: 2.4 -> 2.6 giay.
- Medkit: HP 10 -> 55 va 10 -> 56; use time 3.36 giay fallback -> 3.2 giay.
- Gia AK: 60 -> 275; patrol loot rolls: 1-1 -> 2-3; medkit output: 1 -> 2; Engineering XP muc 1: 2 -> 3; trade rounds: 10 -> 11.

Bundle #27: `727d46a104f0256be8da84ae8fa4adcc3996cdc33ed1d930e24964b9ed4a6d40`.
Bundle #23 truoc va sau QA: `627bb638f962a5a36ba956f8af1064d6f161d2a970a53d5c4657bbec706165da`.

Video: `G:/project/ShadowVale_web/output/designer-audit-2026-11-30/shadowvale-web-unity-verification.mp4`, 1280x720, 46.92 giay, 5458813 bytes. SHA256 video: `4c313c49eee0505790c5d78a14fea3814d222c823c3060fb3fec6a3d4e93aa52`.
Logs, manifest, bundle va `unity-final.xml` cung thu muc artifact; khong commit binary/log/key vao repo.

## Chay lai video

Can hai cap file `before-publish-{manifest,bundle}.json` va `published-{manifest,bundle}.json` lay tu game API. Ban published trong file phai la ban Render dang live khi quay; fixture khong publish hay rollback tren server.

```powershell
$env:SVL_CONTENT_AUDIT_DIR='<thu-muc-artifact>'
$env:SVL_API_BASE_URL='https://shadowvale-web.onrender.com'
$env:SVL_TELEMETRY='0'
```

Game key doc tu config local gitignored hoac `SVL_GAME_KEY`. Chay Unity voi `-projectPath <checkout> -executeMethod ShadowVale.Map01.Tests.PublishedContentVideoTests.Record -logFile <artifact>/unity-video.log`. Fixture dung cache/save QA, tat telemetry va chi do muc tieu co kiem soat; khong thay the full combat playtest. Khong mo hai Editor tren cung checkout.

## Phan chua day du theo proposal

Quest state machine/reward, generic recipe skill/station, model/class vu khi moi va scene geometry/spawn tuy y chua duoc tao tu web JSON. Cac field stamina/cures/extra effects da duoc giu trong consumable model nhung chua co generic gameplay consumer. Can task rieng de hoan thanh data-driven authoring tong quat.

Bao cao web day du va cac commit BE/FE o `ShadowVale_web/docs/DESIGNER_UNITY_AUDIT_2026-11-30.md`. BE da bo sung validation skill theo gioi han Unity; FE da tang auth timeout cho Render cold start. Code FE/BE o Khoa, chua deploy tu Khoa.
