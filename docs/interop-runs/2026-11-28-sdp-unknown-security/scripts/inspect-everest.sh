#!/usr/bin/env bash
for a in dc2 d20 mux; do
  echo "== $a"
  sed -e 's/\x1b\[[0-9;]*m//g' /home/ahzf/sdp-ssh-probe/everest/$a/their-side.log \
    | grep -aiE "timeout|timer|dlink|D-LINK|Set PWM|communication setup|Shutdown|stop|state" \
    | grep -avE "Received packet|SDP requested" | tail -25
done
