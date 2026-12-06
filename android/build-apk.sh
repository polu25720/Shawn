#!/usr/bin/env bash
# 把仓库根目录的 index.html 打包成安卓安装包 stargazing.apk。
# 由 GitHub Actions 自动运行（见 .github/workflows/build-apk.yml），不需要手动执行。
set -euo pipefail
BUILD_NO="${1:-1}"
SDK="${ANDROID_HOME:-${ANDROID_SDK_ROOT:-}}"
[ -d "$SDK" ] || { echo "找不到 Android SDK"; exit 1; }
BT="$(ls -d "$SDK"/build-tools/*/ | sort -V | tail -1)"
PLATFORM="$(ls -d "$SDK"/platforms/android-*/ | sort -V | tail -1)android.jar"
echo "build-tools: $BT"; echo "platform: $PLATFORM"

rm -rf build && mkdir -p build/assets build/classes build/dex
cp index.html build/assets/index.html

"$BT/aapt2" compile --dir android/res -o build/res.zip
"$BT/aapt2" link -o build/unsigned.apk -I "$PLATFORM" \
  --manifest android/AndroidManifest.xml -A build/assets \
  --min-sdk-version 24 --target-sdk-version 34 \
  --version-code "$BUILD_NO" --version-name "1.$BUILD_NO" build/res.zip

javac -encoding UTF-8 -source 8 -target 8 -classpath "$PLATFORM" -d build/classes $(find android/src -name '*.java')
"$BT/d8" --lib "$PLATFORM" --min-api 24 --output build/dex $(find build/classes -name '*.class')
(cd build/dex && zip -q ../unsigned.apk classes.dex)

"$BT/zipalign" -f -p 4 build/unsigned.apk build/aligned.apk
"$BT/apksigner" sign --ks android/release.keystore --ks-key-alias stargazing \
  --ks-pass pass:stargazing2026 --key-pass pass:stargazing2026 \
  --out stargazing.apk build/aligned.apk
"$BT/apksigner" verify --print-certs stargazing.apk | head -3
ls -la stargazing.apk
