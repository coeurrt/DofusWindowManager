@echo off
setlocal
title Publier Dofus Window Manager sur GitHub
set "dwmGit=C:\Program Files\Git\bin\git.exe"
set "dwmRepo=%~dp0.."
if not exist "%dwmGit%" (
  echo Git est introuvable dans C:\Program Files\Git.
  echo Installez Git pour Windows ou utilisez Git depuis votre terminal.
  pause
  exit /b 1
)
echo Envoi des sources, de l'historique et des 9 tags vers :
echo https://github.com/coeurrt/DofusWindowManager
echo.
echo Le depot GitHub doit deja exister. Une connexion GitHub peut etre demandee.
echo Aucun historique distant ne sera remplace par force.
echo.
"%dwmGit%" -C "%dwmRepo%" push --atomic https://github.com/coeurrt/DofusWindowManager.git main --tags
if errorlevel 1 (
  echo.
  echo Envoi interrompu. Consultez le message Git ci-dessus.
  echo Si le depot n'existe pas, creez un depot prive nomme DofusWindowManager,
  echo sans README, licence ni gitignore, puis relancez ce fichier.
  pause
  exit /b 1
)
echo.
echo Sources, historique complet et tags envoyes avec succes.
pause
