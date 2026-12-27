@echo off
setlocal
if not defined VC exit /b 1
call "%VC%" >nul || exit /b 1
cl /nologo /O2 /MT /EHsc /std:c++17 /Fo:build\Adapter.obj /Fe:build\OrbitAdapter.exe Adapter.cpp /link /SUBSYSTEM:WINDOWS /DYNAMICBASE /NXCOMPAT

