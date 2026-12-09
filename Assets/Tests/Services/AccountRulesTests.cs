using Game.Services.Backend;
using NUnit.Framework;

namespace Game.Services.Tests
{
    public sealed class AccountRulesTests
    {
        [Test]
        public void ValidUsernameAndPassword_HaveNoProblem()
        {
            Assert.IsNull(AccountRules.Check("alan_z", "Forge2026!"));
            Assert.IsNull(AccountRules.Check("a.b-c@d", "Aa1!aaaa"));
        }

        [TestCase("ab", "Forge2026!")]                         // username too short
        [TestCase("abcdefghijklmnopqrstu", "Forge2026!")]      // username too long (21)
        [TestCase("alan z", "Forge2026!")]                     // space is not allowed
        [TestCase("alan", "Fo2026!")]                          // password too short
        [TestCase("alan", "forge2026!")]                       // no upper case
        [TestCase("alan", "FORGE2026!")]                       // no lower case
        [TestCase("alan", "ForgeForge!")]                      // no digit
        [TestCase("alan", "Forge2026x")]                       // no symbol
        [TestCase("", "")]                                     // empty
        public void InvalidInput_GetsAMessage(string username, string password)
        {
            Assert.IsNotNull(AccountRules.Check(username, password));
        }
    }
}
