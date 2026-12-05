$loc = $(Get-Location)
cd -Path "$loc\..\..\"
dotnet publish Permastead.Desktop/Permastead.Desktop.csproj -r win-x64 -c Release -p:SelfContained=True -p:IncludeAllContentForSelfExtract=True -p:PublishSingleFile=True -o bin/Release/net10.0/publishWin
cd -Path "$loc"
