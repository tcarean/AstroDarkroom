if exist "artifacts\0.9.0\" rmdir /s /q "artifacts\0.9.0"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/release.ps1 -Version 0.9.0 -PublishOnly

pause