#!/usr/bin/env bash
# Builds the station of the -2 provisioning arms: our SECC program, with JosevSecc2 where it makes a Secc2.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"
secc=../../../../../libs/EVSimulatorApp/libs/WWCP_ISO15118/WWCP_ISO15118_SECC
mkdir -p obj
sed 's/new Secc2(args\.Mode/new JosevSecc2(args.Mode/; s/^\( *\)InstalledMeter = MeterOf(args),$/&\n\1OfferCertificateService = true,/' "$secc/Program.cs" > obj/Program.g.cs
[ "$(grep -c 'new JosevSecc2(\|OfferCertificateService = true' obj/Program.g.cs)" = 2 ] || { echo "Program.cs has changed, look at the sed above" >&2; exit 1; }
dotnet build station.csproj -c Release -nodeReuse:false "$@"
