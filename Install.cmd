@echo off
title Wallpaper Picker setup
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1" -Ask -Open
if errorlevel 1 pause
