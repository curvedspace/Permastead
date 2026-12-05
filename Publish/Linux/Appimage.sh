#!/bin/bash

echo 'Copyright 2020-2023 dan0v

Licensed under the Apache License, Version 2.0 (the "License");
you may not use this file except in compliance with the License.
You may obtain a copy of the License at

    http://www.apache.org/licenses/LICENSE-2.0

Unless required by applicable law or agreed to in writing, software
distributed under the License is distributed on an "AS IS" BASIS,
WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
See the License for the specific language governing permissions and
limitations under the License.
'

set -euo pipefail

# Always run relative to this script's folder (Publish/Linux), wherever it is invoked from.
ORIGIN="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ORIGIN/../.."

PUBLISH_DIR="bin/Release/net10.0/publishLinux"
rm -rf "$PUBLISH_DIR"
mkdir -p "$PUBLISH_DIR"
dotnet publish Permastead.Desktop/Permastead.Desktop.csproj -r linux-x64 -c Release -p:SelfContained=True -o "$PUBLISH_DIR"
cd "$ORIGIN"

cd "Sources"
unzip -o appimagetool-x86_64.AppImage.zip
cd "$ORIGIN"
chmod +x Sources/appimagetool-x86_64.AppImage

APP_NAME="Permastead"
APP_OUTPUT_PATH="Build"
PUBLISH_OUTPUT_DIRECTORY="../../bin/Release/net10.0/publishLinux/."
APP_TAR_NAME1="Permastead"
APP_TAR_NAME2="linux_AppImage_x86_64"

if [ -d "$APP_OUTPUT_PATH" ]
then
    rm -rf "$APP_OUTPUT_PATH"
fi

mkdir -p "$APP_OUTPUT_PATH/$APP_NAME/usr/bin"
mkdir -p "$APP_OUTPUT_PATH/$APP_NAME/usr/share/metainfo"

cp -a "$PUBLISH_OUTPUT_DIRECTORY" "$APP_OUTPUT_PATH/$APP_NAME/usr/bin/"
cp -a "Sources/AppRun" "$APP_OUTPUT_PATH/$APP_NAME/AppRun"
cp -a "Sources/permastead.desktop" "$APP_OUTPUT_PATH/$APP_NAME/permastead.desktop"
cp -a "Sources/permastead.appdata.xml" "$APP_OUTPUT_PATH/$APP_NAME/usr/share/metainfo/permastead.appdata.xml"
cp -a "Sources/icn.png" "$APP_OUTPUT_PATH/$APP_NAME/icn.png"

chmod 755 "$APP_OUTPUT_PATH/$APP_NAME/AppRun"

#cp "../../NOTICE.txt" "$APP_OUTPUT_PATH/NOTICE.txt"
#cp "../../LICENSE.txt" "$APP_OUTPUT_PATH/LICENSE.txt"

# Version comes from Directory.Build.props (single source of truth).
VERSION=$(cd "$ORIGIN/../.." && dotnet msbuild Permastead.Desktop/Permastead.Desktop.csproj -getProperty:Version)

cd "$APP_OUTPUT_PATH"

ARCH=x86_64 ../Sources/appimagetool-x86_64.AppImage -n "$APP_NAME"

tar -czvf "$APP_TAR_NAME1$VERSION$APP_TAR_NAME2.tar.gz" "Permastead-x86_64.AppImage" 
mv "$APP_TAR_NAME1$VERSION$APP_TAR_NAME2.tar.gz" ../../"$APP_TAR_NAME1$VERSION$APP_TAR_NAME2.tar.gz"
