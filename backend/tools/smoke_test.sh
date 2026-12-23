#!/usr/bin/env bash
# Checks the main flows against a running API and a real PostgreSQL database.
# The other tests use an in-memory database, which accepts things PostgreSQL rejects.
# Usage: smoke_test.sh http://localhost:5266
set -euo pipefail

api="$1/api"
email="smoke-$(date +%s)-$RANDOM@ruru.test"

fail() { echo "Smoke test failed: $1" >&2; exit 1; }
# send METHOD PATH [JSON]: prints the response body; fails on any non-2xx status.
send() {
  curl --silent --show-error --fail-with-body -X "$1" "$api$2" -H 'Content-Type: application/json' \
    ${token:+-H "Authorization: Bearer $token"} ${3:+--data "$3"}
}

token=""
send POST /auth/register "{\"firstName\":\"Smoke\",\"lastName\":\"Test\",\"email\":\"$email\",\"dateOfBirth\":\"1994-06-15\",\"password\":\"smoke-test-1\",\"confirmPassword\":\"smoke-test-1\"}" > /dev/null
token=$(send POST /auth/login "{\"email\":\"$email\",\"password\":\"smoke-test-1\"}" | jq -r .token)
echo "Registered and logged in"

exercise=$(send GET '/exercise?search=bench' | jq -r '.[0].id')
[ "$exercise" != null ] || fail "the exercise catalogue is empty"
workout=$(send POST /workout "{\"name\":\"Push day\",\"exercises\":[{\"exerciseId\":\"$exercise\",\"sets\":[{\"weight\":62.5,\"reps\":8}]}]}" | jq -r .id)
send GET /workout | jq -e '.[0].exercises[0].sets[0].weight == 62.5' > /dev/null || fail "the saved workout didn't come back"
before=$(send GET /workout | jq -r '.[0].date')
[ "$(send GET "/workout?before=$before" | jq length)" = 0 ] || fail "paging returned the same workout again"
send DELETE "/workout/$workout"
[ "$(send GET /workout | jq length)" = 0 ] || fail "the workout wasn't deleted"
echo "Saved, listed and deleted a workout"

send GET /onboarding | jq -e '.answers.dateOfBirth == "1994-06-15"' > /dev/null || fail "the date of birth wasn't stored"
send POST /auth/forgot-password "{\"email\":\"$email\"}" > /dev/null

# Leave a workout behind, so deleting the account has something to take with it.
send POST /workout "{\"name\":\"Last one\",\"exercises\":[{\"exerciseId\":\"$exercise\",\"sets\":[{\"weight\":60,\"reps\":5}]}]}" > /dev/null
send POST /auth/delete-account '{"password":"smoke-test-1"}' > /dev/null
[ "$(curl --silent --output /dev/null --write-out '%{http_code}' "$api/workout" -H "Authorization: Bearer $token")" = 401 ] || fail "a deleted account can still use its session"
echo "Deleted the account"
echo "Smoke test passed"
