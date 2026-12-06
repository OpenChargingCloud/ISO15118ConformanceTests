/*
 * Copyright (c) 2021-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP ISO/IEC 15118 <https://github.com/OpenChargingCloud/WWCP_ISO15118>
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using NUnit.Framework;

namespace ISO15118ConformanceTests.Simulation.TestData
{
    /// <summary>
    /// Takes the CAs of a test PKI out of the Windows intermediate CA stores again, where Windows' TLS put them.
    /// </summary>
    /// <remarks>
    /// On Windows, <see cref="System.Net.Security.SslStreamCertificateContext"/> checks whether the operating
    /// system can build the chain of a certificate it is given intermediates for. When it cannot, it adds the
    /// intermediates to the "Intermediate Certification Authorities" store, so that Schannel can send them: the
    /// local machine's store if it may write there, otherwise the current user's. Nothing takes them out again.
    /// <para>
    /// Every <see cref="V2GTestPki"/> is such a chain, and every one has a name of its own (see
    /// <see cref="V2GTestPki.Create"/>), so every run of the mutual-TLS tests left two more Vehicle Sub-CAs
    /// behind. By 2026-12-06, CurrentUser\CA held 118 of them. The store is shared by every process of the
    /// user, and every context built and every chain built with custom trust loads all of it. With no end
    /// to the growth, that load becomes the cost of every TLS test on the machine: Hermod measured about
    /// 0.14 ms of CPU per certificate when its own tests had left 3,825 behind, and added the same helper
    /// (HermodTests/Helpers/InstalledAuthorities.cs). At 118 the count did not show yet: opening the store
    /// cost some 0.4 s of CPU on that day both before and after they were removed.
    /// </para>
    /// </remarks>
    internal static class InstalledAuthorities
    {
        /// <summary>
        /// Removes the given certificates from the intermediate CA stores of the local machine and of the
        /// current user, wherever they are found. Does nothing on other operating systems than Windows.
        /// </summary>
        /// <remarks>
        /// By thumbprint, so nothing but these certificates is touched, whatever its name.
        /// <para>
        /// The local machine's store goes first. An elevated process, such as one on a CI runner, may write
        /// there, so that is where .NET puts them. The current user's store lists the machine's certificates
        /// too, but cannot remove them ("Access is denied"), so they must be gone from the machine's store
        /// before the user's is cleaned. An unelevated process cannot write the machine's store, so .NET can
        /// have put nothing there either.
        /// </para>
        /// <para>
        /// A cleanup that is refused is written to the test's output and does not fail the test: what it leaves
        /// behind costs time, not correctness.
        /// </para>
        /// </remarks>
        /// <param name="authorities">The CA certificates of a test PKI.</param>
        /// <returns>How many certificates were removed.</returns>
        public static int Remove(IEnumerable<X509Certificate2> authorities)
        {
            if (!OperatingSystem.IsWindows())
                return 0;

            var thumbprints = authorities.Select(authority => authority.Thumbprint)
                                         .Distinct(StringComparer.OrdinalIgnoreCase)
                                         .ToArray();

            if (thumbprints.Length == 0)
                return 0;

            return RemoveFrom(StoreLocation.LocalMachine, thumbprints) +
                   RemoveFrom(StoreLocation.CurrentUser,  thumbprints);
        }

        private static int RemoveFrom(StoreLocation location, string[] thumbprints)
        {
            using var store = new X509Store(StoreName.CertificateAuthority, location);

            try
            {
                store.Open(OpenFlags.ReadWrite | OpenFlags.OpenExistingOnly);
            }
            catch (CryptographicException e)
            {
                // The machine's store, unelevated, is the usual case and needs no word: nothing can have been
                // added there either.
                if (location != StoreLocation.LocalMachine)
                    TestContext.Out.WriteLine($"Could not open {location}\\CA to take test CAs out of it: {e.Message}");

                return 0;
            }

            // Every certificate of the store comes out as an object of its own.
            var all     = store.Certificates;
            var removed = 0;

            try
            {
                foreach (var installed in all)
                {
                    if (!thumbprints.Contains(installed.Thumbprint, StringComparer.OrdinalIgnoreCase))
                        continue;

                    try
                    {
                        store.Remove(installed);
                        removed++;
                    }
                    catch (CryptographicException e)
                    {
                        TestContext.Out.WriteLine($"Could not take '{installed.Subject}' out of {location}\\CA: {e.Message}");
                    }
                }
            }
            finally
            {
                foreach (var certificate in all)
                    certificate.Dispose();
            }

            return removed;
        }
    }
}
