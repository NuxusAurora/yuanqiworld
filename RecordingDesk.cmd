@echo off
set "RecordingPlayer=%~dp0Generated\Acceptance\recording-desk-edit-20261007\PlayerFinal\SingleGunSlice.exe"
if not exist "%RecordingPlayer%" set "RecordingPlayer=%~dp0Generated\Acceptance\recording-desk-20261007\PlayerExportFinal\SingleGunSlice.exe"
if not exist "%RecordingPlayer%" set "RecordingPlayer=%~dp0Builds\SingleGunSlice.exe"
if not exist "%RecordingPlayer%" (
  echo Build the game Player first. See RUNBOOK.md.
  pause
  exit /b 1
)
start "" "%RecordingPlayer%" -recordingDesk -screen-width 1600 -screen-height 900 -screen-fullscreen 0 %*
