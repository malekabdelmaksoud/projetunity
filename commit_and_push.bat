@echo off
cd /d c:\Users\pc\Desktop\gamescaracters
del /f /q ".git\index.lock" 2>nul
timeout /t 1 /nobreak >nul
git add -A
git commit -m "fix: Fix all 12 character orientations, improve Main Menu visuals, add procedural audio"
git push origin main
echo Push complete.
