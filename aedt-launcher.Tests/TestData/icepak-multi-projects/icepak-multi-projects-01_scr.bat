set ICEPAK_LICENSING=ice-ppe
set FLUENT_INC=C:/Program Files/ANSYS Inc/v242/fluent
set ANSYS_FLCONSOLE_PATH=C:/Program Files/ANSYS Inc/v242/fluent/fluent24.2.0/launcher/win64
set FLUENT_ARCH=win64
set ANSWAIT=1
del icepak-multi-projects-01.resd
del icepak-multi-projects-01.srp
del icepak-multi-projects-01.*.out
del icepak-multi-projects-01_*.out
"C:\Program Files\ANSYS Inc\v242\fluent\ntbin\win64\fluent.exe" 3ddp -r24.2.0 -hidden -nm -g   -i icepak-multi-projects-01.uns_in
del icepak-multi-projects-01.uns_pid
