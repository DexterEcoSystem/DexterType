@echo off
dotnet publish DexterType.csproj -c Release -r win-x64 --self-contained false -o publish
echo.
echo Готово: publish\DexterType.exe
pause
