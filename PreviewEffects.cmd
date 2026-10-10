@echo off
set "PreviewPlayer=%~dp0Generated\Acceptance\ice-clash-20261009\PlayerRendered\SingleGunSlice.exe"
if not exist "%PreviewPlayer%" set "PreviewPlayer=%~dp0Generated\Acceptance\mirror-deflect-20261009\PlayerContactVerified\SingleGunSlice.exe"
if not exist "%PreviewPlayer%" set "PreviewPlayer=%~dp0Generated\Acceptance\energy-absolute-block-20261009\PlayerFinal\SingleGunSlice.exe"
if not exist "%PreviewPlayer%" set "PreviewPlayer=%~dp0Generated\Acceptance\featured-interactions-20261009\PlayerVerified\SingleGunSlice.exe"
if not exist "%PreviewPlayer%" set "PreviewPlayer=%~dp0Generated\Acceptance\steel-dragon-claw-20261007\PlayerLeftRight\SingleGunSlice.exe"
if not exist "%PreviewPlayer%" set "PreviewPlayer=%~dp0Generated\Acceptance\dark-trap-20261007\PlayerFinal\SingleGunSlice.exe"
if not exist "%PreviewPlayer%" set "PreviewPlayer=%~dp0Generated\Acceptance\lightning-dragon-claw-20261007\PlayerFinal\SingleGunSlice.exe"
if not exist "%PreviewPlayer%" set "PreviewPlayer=%~dp0Generated\Acceptance\qing-vfx-20261007\Player\SingleGunSlice.exe"
if not exist "%PreviewPlayer%" set "PreviewPlayer=%~dp0Generated\Acceptance\vfx-preview-20261007\Player\SingleGunSlice.exe"
if not exist "%PreviewPlayer%" set "PreviewPlayer=%~dp0Builds\SingleGunSlice.exe"
if not exist "%PreviewPlayer%" (
  echo Build the game Player first. See RUNBOOK.md.
  pause
  exit /b 1
)
start "" "%PreviewPlayer%" -vfxPreview
