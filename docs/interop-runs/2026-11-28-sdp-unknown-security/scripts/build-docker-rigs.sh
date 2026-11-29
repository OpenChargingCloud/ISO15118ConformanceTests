#!/usr/bin/env bash
# Rebuild the transient Docker images of the Josev SECC and of eVDriveFlow, in parallel.
OUT=/home/ahzf/sdp-ssh-probe
mkdir -p $OUT
( cd /home/ahzf/josev-src && docker compose build secc > $OUT/build-josev.log 2>&1; echo "josev exit $?" >> $OUT/build-josev.log ) &
( bash /home/ahzf/edf/build.sh > $OUT/build-edf.log 2>&1; echo "edf exit $?" >> $OUT/build-edf.log ) &
wait
tail -3 $OUT/build-josev.log
tail -3 $OUT/build-edf.log
docker images --format '{{.Repository}}:{{.Tag}} {{.CreatedSince}}' | grep -iE 'josev|iso15118|edf'
