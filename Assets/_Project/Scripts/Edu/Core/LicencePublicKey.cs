namespace Ushqyr.Edu
{
    /// <summary>
    /// The public half of the vendor's licence key, built into the simulator (EDU_PLAN §10). Written by
    /// <c>Tools/Licence/New-LicenceKey.ps1</c> when the key pair is made; the private half never comes near this
    /// repository or any build. While both are empty the build asks for no licence (a development build).
    /// </summary>
    public static class LicencePublicKey
    {
        public const string Modulus = "";
        public const string Exponent = "";
    }
}
