namespace Game.Services.Backend
{
    /// <summary>
    /// The username and password rules of Unity Authentication (Lesson 6, slide 18),
    /// checked on the phone first so the player gets a clear message without a network call.
    /// </summary>
    public static class AccountRules
    {
        /// <summary>Returns what is wrong, or null when both are valid.</summary>
        public static string Check(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || username.Length < 3 || username.Length > 20)
                return "Username: 3 to 20 characters.";
            foreach (char c in username)
                if (!IsAsciiLetterOrDigit(c) && ".-@_".IndexOf(c) < 0)
                    return "Username: letters, digits and . - @ _ only.";

            if (string.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 30)
                return "Password: 8 to 30 characters.";
            bool upper = false, lower = false, digit = false, symbol = false;
            foreach (char c in password)
            {
                if (c >= 'A' && c <= 'Z') upper = true;
                else if (c >= 'a' && c <= 'z') lower = true;
                else if (c >= '0' && c <= '9') digit = true;
                else symbol = true;
            }
            if (!upper || !lower || !digit || !symbol)
                return "Password needs an upper case letter, a lower case letter, a digit and a symbol.";

            return null;
        }

        private static bool IsAsciiLetterOrDigit(char c) =>
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
    }
}
