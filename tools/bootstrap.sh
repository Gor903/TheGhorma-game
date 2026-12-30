#!/usr/bin/env bash
# Applies project settings and regenerates art and scene; idempotent.
#
#   tools/bootstrap.sh setup    art, scene and release settings
#   tools/bootstrap.sh art      only the drawings and their sets
#   tools/bootstrap.sh levels   only the level for two and its link in the config
#   tools/bootstrap.sh verify   read every committed setting back (run after setup in a fresh launch)
#   tools/bootstrap.sh frame    capture world frames for a visual check
#   tools/bootstrap.sh relations    only the frames of trust, peace and the throw
set -uo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/_unity.sh"

mode="${1:-setup}"

# The marker line decides: a batch editor exits 0 when compilation fails before the method is reached.
run_step() {
  local name="$1" marker="$2"; shift 2
  run_unity "$name" "$@"
  local status=$?
  assert_log_clean "$LOG_DIR/$name.log" || status=1
  if ! grep -q "$marker" "$LOG_DIR/$name.log"; then
    fail "$name never reported success; the method may not have run"
    status=1
  fi
  return "$status"
}

case "$mode" in
  setup) run_step setup "\[Hidden\] CI step OK" -nographics -quit -executeMethod Hidden.Editor.ProjectBootstrap.CISetup ;;
  art) run_step art "\[Hidden\] CI step OK" -nographics -quit -executeMethod Hidden.Editor.ProjectBootstrap.CIArt ;;
  levels) run_step levels "\[Hidden\] CI step OK" -nographics -quit -executeMethod Hidden.Editor.ProjectBootstrap.CILevels ;;
  verify) run_step verify "\[Hidden\] PREFLIGHT OK" -nographics -quit -executeMethod Hidden.Editor.ReleaseTool.CIVerify ;;
  # No -nographics: the capture renders real pictures, which needs a graphics device.
  frame) HIDDEN_ARTIFACTS="$ARTIFACTS" run_step frame "\[Hidden\] FRAMES OK" -quit -executeMethod Hidden.Editor.FrameCapture.CICapture ;;
  relations) HIDDEN_ARTIFACTS="$ARTIFACTS" run_step relations "\[Hidden\] FRAMES OK" -quit -executeMethod Hidden.Editor.FrameCapture.CICaptureRelations ;;
  *) echo "usage: $0 [setup|art|levels|verify|frame|relations]" >&2; exit 2 ;;
esac
status=$?

if [ "$status" -eq 0 ]; then echo "bootstrap $mode: OK"; else echo "bootstrap $mode: FAILED" >&2; fi
exit "$status"
