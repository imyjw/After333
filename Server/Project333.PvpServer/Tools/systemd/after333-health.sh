#!/bin/sh
# Probe only this host. HTTP errors still prove the process can answer.
set -eu
PATH=/usr/bin:/bin
export PATH
unit=after333.service
url=http://127.0.0.1:7333/health
invocation() {
    systemctl show --property=InvocationID --value "$unit"
}

initial=$(invocation)
[ -n "$initial" ] || exit 0

same_service() {
    systemctl is-active --quiet "$unit" &&
        [ "$(invocation)" = "$initial" ]
}

# A single probe never restarts the game. Ignore tooling errors and any
# response from HTTP, including throttling and dependency errors.
for attempt in 1 2 3; do
    same_service || exit 0
    if curl -q --noproxy '*' --silent --output /dev/null --max-time 5 "$url"; then
        exit 0
    else
        result=$?
    fi
    case "$result" in
        7|28|52|56) ;;
        *) echo "Local probe error $result, skipping recovery" >&2; exit 1 ;;
    esac
    echo "Local health connection failed ($result), attempt $attempt of 3" >&2
    if [ "$attempt" != 3 ]; then sleep 30; fi
done

# Never start an inactive game or replace a queued maintenance job.
same_service || exit 0
echo "No response from the same game process on three checks. Requesting recovery." >&2
exec systemctl --job-mode=fail --no-block try-restart "$unit"
