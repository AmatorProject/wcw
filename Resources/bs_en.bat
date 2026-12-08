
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
set /p "SYS=Select system drive: "
set "SYS=%SYS:~0,1%"
echo.

echo System selected, drive %SYS%.
echo.
echo Warning! Drive %SYS% is not recommended for storing the WIM image.
echo.
set /p "DST=Select drive for WIM image: "
set "DST=%DST:~0,1%"
echo.

set /p "SYSNAME=Enter image name: "
echo.

set /p "WIMNAME=Enter WIM file name: "
echo.

:CONFIRM
cls

echo ==========================================
echo          CONFIRM SELECTION
echo ==========================================
echo.
echo System image: %SYS%:
echo WIM image:    %DST%:\%WIMNAME%.wim
echo System name:  %SYSNAME%
echo Image name:   %WIMNAME%
echo.
echo ==========================================
echo.
echo [Y] Yes  - Start
echo [N] No   - Back to start
echo [E] Exit - Exit
echo.

choice /c YNE /n /m "Make your choice: "

if errorlevel 3 exit /b
if errorlevel 2 goto START
if errorlevel 1 goto BACKUP

:BACKUP
echo.
dism /Capture-Image /ImageFile:"%DST%:\%WIMNAME%.wim" /CaptureDir:"%SYS%:\" /Name:"%SYSNAME%" /Compress:max /CheckIntegrity
exit /b
