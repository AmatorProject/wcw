
@echo off
chcp 65001 >nul
title DISM System Backup

:START
cls

echo ==========================================
echo          DISM SYSTEM BACKUP
echo ==========================================
echo.

(
    echo list volume
    echo exit
) | diskpart

echo.
set /p "SYS=Вибрати системний диск: "
set "SYS=%SYS:~0,1%"
echo.


echo Систему вибрано, диск %SYS%.
echo.
echo Увага! Диск %SYS% не рекомендується для зберігання WIM-образу.
echo.
set /p "DST=Вибрати диск для WIM-образу: "
set "DST=%DST:~0,1%"
echo.

set /p "SYSNAME=Додати назву образу: "
echo.

set /p "WIMNAME=Додати ім'я файлу WIM: "
echo.

:CONFIRM
cls

echo ==========================================
echo          ПЕРЕВІРКА ВИБОРУ
echo ==========================================
echo.
echo Образ системи: %SYS%:
echo WIM-образ:     %DST%:\%WIMNAME%.wim
echo Назва системи: %SYSNAME%
echo Ім'я образу:   %WIMNAME%
echo.
echo ==========================================
echo.
echo [Y] Yes  - Запустити
echo [N] No   - На початок
echo [E] Exit - Вихід
echo.

choice /c YNE /n /m "Зробіть вибір: "

if errorlevel 3 exit /b
if errorlevel 2 goto START
if errorlevel 1 goto BACKUP

:BACKUP
echo.
dism /Capture-Image /ImageFile:"%DST%:\%WIMNAME%.wim" /CaptureDir:"%SYS%:\" /Name:"%SYSNAME%" /Compress:max /CheckIntegrity
exit /b
