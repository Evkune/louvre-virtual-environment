#!/usr/bin/env bash
# Publish static Build/WebGL output to an orphan gh-pages branch without polluting main.
set -euo pipefail

REPO_ROOT="$(git rev-parse --show-toplevel)"
BUILD_DIR="$REPO_ROOT/Build/WebGL"
REMOTE="${1:-origin}"
BRANCH="gh-pages"

if [ ! -f "$BUILD_DIR/index.html" ]; then
    echo "Error: WebGL build not found at $BUILD_DIR/index.html" >&2
    echo "Build the WebGL target in Unity first (output path: Build/WebGL)." >&2
    exit 1
fi

TMP_WORKTREE="$(mktemp -d /tmp/louvre-gh-pages-XXXXXX)"
cleanup() {
    git -C "$REPO_ROOT" worktree remove --force "$TMP_WORKTREE" 2>/dev/null || true
    rm -rf "$TMP_WORKTREE"
}
trap cleanup EXIT

git -C "$REPO_ROOT" worktree add --detach "$TMP_WORKTREE"
cd "$TMP_WORKTREE"

if git show-ref --verify --quiet "refs/heads/$BRANCH"; then
    git checkout "$BRANCH"
    git rm -rf . >/dev/null 2>&1 || true
else
    git checkout --orphan "$BRANCH"
    git rm -rf . >/dev/null 2>&1 || true
fi

cp -r "$BUILD_DIR"/. "$TMP_WORKTREE"/
touch "$TMP_WORKTREE/.nojekyll"

git add -A
if git diff --cached --quiet; then
    echo "No changes to publish on $BRANCH."
else
    git commit -m "deploy WebGL build to GitHub Pages"
fi

if git remote get-url "$REMOTE" >/dev/null 2>&1; then
    echo "Pushing $BRANCH to $REMOTE..."
    git push -u "$REMOTE" "$BRANCH" --force-with-lease
    echo "Done. Enable GitHub Pages from branch '$BRANCH' (root folder) in repository Settings -> Pages."
else
    echo "Local branch '$BRANCH' updated. Add your GitHub remote first, then run:"
    echo "  git push -u origin $BRANCH"
fi
