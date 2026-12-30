#!/bin/zsh
# Puts the game online for browsers: https://alightsnack.522.games, where the play button on 522.games goes. Runs on
# August's Mac, like deploy.sh and deploy_windows.sh, which do the downloads.
#   Tools/Deploy/deploy_web.sh            the last commit
#   Tools/Deploy/deploy_web.sh <commit>   another one, to go back
# With TRY=<folder> in front, nothing is uploaded, and the folder has the result.
# Builds in a copy, so edits that are not committed stay out and Unity may stay open. Uploads it to Cloudflare Pages, project
# 522-alightsnack, and compares. Stops at the first problem; until the upload, players keep the version they have.
# Needs Unity's "Web Build Support" and `npx wrangler login`.
set -e -o pipefail
SITE=https://alightsnack.522.games PROJECT=522-alightsnack
step() { print -P "%B== $1%b" }

repo=${0:A:h:h:h}; commit=$(git -C $repo rev-parse --short "${1:-HEAD}^{commit}")
[[ -n $TRY ]] || npx --yes wrangler@4 whoami | grep -q "logged in" || { echo "First: npx wrangler@4 login"; exit 1 }
work=$(mktemp -d); trap 'rm -rf "${work:?}"' EXIT
step "Copying $commit: $(git -C $repo log -1 --format=%s $commit)"
cp -Rc $repo $work/game; cd $work/game; rm -rf Temp
git checkout -q --force --detach $commit; git clean -fdq
# What Unity made for browsers last time. Without it, all pictures and sounds are packed again
cache=~/Library/Caches/a-light-snack-web
if [[ -d $cache ]]; then rm -rf Library; cp -Rc $cache Library; fi

step "Building"
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
site=$work/site
"/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity" -batchmode -quit -nographics -projectPath $PWD \
  -buildTarget WebGL -executeMethod LightSnack.Editing.ComputerBuild.Web -out $site -logFile $work/unity.log ||
  { grep -E "error|Error" $work/unity.log | sort -u | head -20; exit 1 }
rm -rf "${cache:?}"; cp -Rc Library $cache

# Unity has pressed its files, so the browser is told how to unpack each. They get no long cache: while an upload spreads,
# Pages may answer a name that it does not know yet with index.html, and a browser would keep that.
for file in $site/Build/*.br; do
  case $file in *.js.br) type=application/javascript;; *.wasm.br) type=application/wasm;; *) type=application/octet-stream;; esac
  print "/Build/${file:t}\n  Content-Encoding: br\n  Content-Type: $type"
done > $site/_headers
big=($site/**/*(.LM+25N)); [[ -z $big ]] || { echo "Pages takes no file over 25 MB: $big"; exit 1 }
if [[ -n $TRY ]]; then mkdir -p $TRY; cp -R $site/ $TRY; step "In $TRY"; exit; fi

step "Uploading"
cd $work; WRANGLER_HIDE_BANNER=true npx --yes wrangler@4 pages deploy $site --project-name $PROJECT --branch main --commit-dirty=true
for try in {1..12}; do
  curl -fsS "$SITE/?$commit-$try" -o online.html && cmp -s $site/index.html online.html && break
  [[ $try -lt 12 ]] || { echo "$SITE still has something else"; exit 1 }
  sleep 5
done
for file in $site/Build/*; do
  # As they were pressed here. Cloudflare would press the others by itself
  pressed=(); if [[ $file == *.br ]]; then pressed=(-H "Accept-Encoding: br"); fi
  curl -fsS "$SITE/Build/${file:t}?$commit" $pressed -o online; cmp $file online
done
step "Online: $commit at $SITE"
