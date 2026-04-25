#!/usr/bin/env bash
set -euo pipefail

ROOT=$(git rev-parse --show-toplevel 2>/dev/null || true)
if [ -z "$ROOT" ]; then
  echo "Not a git repository. Run this script from inside the repository." >&2
  exit 1
fi
cd "$ROOT"

NO_PUSH=0
BRANCH=submission
IMAGE_TAG=""

while [ $# -gt 0 ]; do
  case "$1" in
    --no-push) NO_PUSH=1; shift ;;
    --image) IMAGE_TAG="$2"; shift 2 ;;
    --branch) BRANCH="$2"; shift 2 ;;
    -h|--help)
      cat <<'USAGE'
Usage: publish-local.sh [--no-push] [--image <image>] [--branch <branch>]

Environment variables required:
  DOCKERHUB_USERNAME  (required)
  DOCKERHUB_TOKEN     (required unless --no-push is used)

Examples:
  DOCKERHUB_USERNAME=me DOCKERHUB_TOKEN=tok ./scripts/ci/publish-local.sh
  DOCKERHUB_USERNAME=me ./scripts/ci/publish-local.sh --no-push
USAGE
      exit 0 ;;
    *) echo "Unknown argument: $1" >&2; exit 2 ;;
  esac
done

if [ -z "${DOCKERHUB_USERNAME:-}" ]; then
  echo "Please set DOCKERHUB_USERNAME environment variable." >&2
  exit 2
fi

if [ "$NO_PUSH" -eq 0 ] && [ -z "${DOCKERHUB_TOKEN:-}" ]; then
  echo "Please set DOCKERHUB_TOKEN environment variable (or run with --no-push)." >&2
  exit 2
fi

GIT_SHA=$(git rev-parse --short HEAD)
if [ -z "$IMAGE_TAG" ]; then
  IMAGE="docker.io/${DOCKERHUB_USERNAME}/rinha-api:submission-${GIT_SHA}"
else
  IMAGE="$IMAGE_TAG"
fi

if [ "$NO_PUSH" -eq 0 ]; then
  echo "Logging to Docker Hub as ${DOCKERHUB_USERNAME}..."
  echo "${DOCKERHUB_TOKEN}" | docker login --username "${DOCKERHUB_USERNAME}" --password-stdin
fi

echo "Building image ${IMAGE} for linux/amd64..."
if [ "$NO_PUSH" -eq 0 ]; then
  docker buildx build --platform linux/amd64 -f api/Dockerfile -t "${IMAGE}" --push api
else
  docker buildx build --platform linux/amd64 -f api/Dockerfile -t "${IMAGE}" --load api
fi

echo "Preparing branch ${BRANCH}..."
git fetch origin || true

# If local branch exists, check it out and attempt to reset to remote if remote exists; handle missing remote branch gracefully.
if git show-ref --verify --quiet "refs/heads/${BRANCH}"; then
  git checkout "${BRANCH}"
  if git ls-remote --heads origin "${BRANCH}" | grep -q .; then
    git reset --hard "origin/${BRANCH}" || true
  else
    echo "Remote branch origin/${BRANCH} not found; skipping reset"
  fi
else
  # Create local branch; if remote exists, base from it
  if git ls-remote --heads origin "${BRANCH}" | grep -q .; then
    git checkout -b "${BRANCH}" "origin/${BRANCH}"
  else
    git checkout -b "${BRANCH}"
  fi
fi

echo "Updating docker-compose.yml -> image: ${IMAGE}"
cp docker-compose.yml docker-compose.yml.bak
sed -i "s|image: rinha-api:latest|image: ${IMAGE}|g" docker-compose.yml

git add docker-compose.yml
if git diff --cached --quiet; then
  echo "No changes to commit."
else
  git commit -m "Prepare submission: pin image ${IMAGE}"
fi

if [ "$NO_PUSH" -eq 0 ]; then
  git push -u origin "${BRANCH}" --force
fi

echo "Done. Image: ${IMAGE}"
exit 0
