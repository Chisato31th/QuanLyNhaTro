@echo off
chcp 65001 >nul
echo ============================================================
echo   TAO CO SO DU LIEU QuanLyNhaTro (LocalDB) - chay 1 lan
echo   Luu y: database QuanLyNhaTro cu (neu co) se bi xoa va tao lai.
echo ============================================================
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Database\CaiDatDatabase.ps1"
echo.
pause
