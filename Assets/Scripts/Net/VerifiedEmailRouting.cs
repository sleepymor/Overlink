namespace Overlink.Net
{
    /// <summary>
    /// The email decisions the login flow makes, kept free of Unity objects so EditMode tests can pin them.
    /// <para>
    /// WebGL skips the six-digit code step. The server then accepts that build without a verified record
    /// (see <c>EmailVerificationModule</c>), so a modified client can bypass the check. That trade was
    /// accepted for the browser build; the desktop build keeps the code step.
    /// </para>
    /// </summary>
    public static class VerifiedEmailRouting
    {
        public const string WebGlPlatform = "webgl";
        public const string DesktopPlatform = "desktop";

#if UNITY_WEBGL && !UNITY_EDITOR
        public const bool IsWebGlBuild = true;
#else
        public const bool IsWebGlBuild = false;
#endif

        public static string ClientPlatform(bool isWebGl) => isWebGl ? WebGlPlatform : DesktopPlatform;

        /// <summary>True when the email code step is skipped for this build.</summary>
        public static bool SkipsEmailCode(bool isWebGl) => isWebGl;

        /// <summary>
        /// The address the server verified for a Google account, or null when the row should stay visible:
        /// the account is not Google, the server has no verified record, or the record is empty.
        /// </summary>
        public static string VerifiedGoogleEmail(AccountKind kind, EmailVerificationState state)
        {
            if (kind != AccountKind.Google || state == null || !state.verified) return null;
            return string.IsNullOrWhiteSpace(state.email) ? null : state.email;
        }
    }
}
