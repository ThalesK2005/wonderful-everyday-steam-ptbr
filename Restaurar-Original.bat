@echo off
chcp 65001 >nul
echo Restaurando arquivos originais da Steam...
node "%~dp0install.mjs" restore
pause
