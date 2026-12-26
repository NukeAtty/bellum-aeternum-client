@echo off

cd /d %~dp0
cd ..

for /d %%f in (* Dependencies\Rampastring.*) do (
	rmdir /q /s "%%f\bin" > nul 2> nul
	rmdir /q /s "%%f\obj" > nul 2> nul
)
