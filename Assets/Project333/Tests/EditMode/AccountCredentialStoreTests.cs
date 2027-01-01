using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using UnityEngine;
using UnityEngine.TestTools;

namespace Project333.Tests.EditMode
{
    public sealed class AccountCredentialStoreTests
    {
        private const string CredentialKey = "Project333.Tests.AccountCredentialStore";
        private const string SecondaryKey = "Project333.Tests.AccountCredentialStore.Secondary";

        private FakeSecureCredentialStore _secureStore;
        private string _tempDpapiDirectory;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(CredentialKey);
            PlayerPrefs.DeleteKey(SecondaryKey);
            PlayerPrefs.Save();
            _secureStore = new FakeSecureCredentialStore();
            AccountCredentialStore.SetStoreForTests(_secureStore);
        }

        [TearDown]
        public void TearDown()
        {
            AccountCredentialStore.ResetStoreForTests();
            AccountSessionState.ClearSavedSession();
            PlayerPrefs.DeleteKey(CredentialKey);
            PlayerPrefs.DeleteKey(SecondaryKey);
            PlayerPrefs.Save();
            if (!string.IsNullOrEmpty(_tempDpapiDirectory) && Directory.Exists(_tempDpapiDirectory))
            {
                try
                {
                    Directory.Delete(_tempDpapiDirectory, recursive: true);
                }
                catch
                {
                }
            }
            _tempDpapiDirectory = null;
        }

        [Test]
        public void ResolveStorageKindForPlatform_SelectsSecureStorageOnAndroidIosAndWindowsStandalone()
        {
            Assert.That(
                AccountCredentialStore.ResolveStorageKindForPlatform(true, false, false, false),
                Is.EqualTo(AccountCredentialStorageKind.AndroidKeystore));
            Assert.That(
                AccountCredentialStore.ResolveStorageKindForPlatform(false, true, false, false),
                Is.EqualTo(AccountCredentialStorageKind.IosKeychain));
            Assert.That(
                AccountCredentialStore.ResolveStorageKindForPlatform(false, false, true, false),
                Is.EqualTo(AccountCredentialStorageKind.WindowsDpapi));
            Assert.That(
                AccountCredentialStore.ResolveStorageKindForPlatform(false, false, true, true),
                Is.EqualTo(AccountCredentialStorageKind.PlayerPrefsDevelopment));
        }

        [Test]
        public void SetString_WithSecureStore_DoesNotKeepCredentialInPlayerPrefs()
        {
            PlayerPrefs.SetString(CredentialKey, "legacy-copy");

            AccountCredentialStore.SetString(CredentialKey, "secure-token");

            Assert.That(_secureStore.TryGetString(CredentialKey, out var savedValue), Is.True);
            Assert.That(savedValue, Is.EqualTo("secure-token"));
            Assert.That(PlayerPrefs.HasKey(CredentialKey), Is.False);
        }

        [Test]
        public void SetString_WhenSecureWriteFails_NeverWritesNewPlaintextToPlayerPrefs()
        {
            _secureStore.FailWrites = true;
            LogAssert.Expect(
                LogType.Error,
                "After333 could not save an account credential to Fake secure storage.");

            AccountCredentialStore.SetString(CredentialKey, "new-secret-token");

            Assert.That(_secureStore.TryGetString(CredentialKey, out _), Is.False);
            Assert.That(PlayerPrefs.HasKey(CredentialKey), Is.False);
        }

        [Test]
        public void GetString_WithLegacyPlayerPrefsCredential_MigratesOnlyAfterEncryptedWriteAndReadBackSucceed()
        {
            PlayerPrefs.SetString(CredentialKey, "legacy-token");
            PlayerPrefs.Save();

            var loadedValue = AccountCredentialStore.GetString(CredentialKey);

            Assert.That(loadedValue, Is.EqualTo("legacy-token"));
            Assert.That(_secureStore.TryGetString(CredentialKey, out var migratedValue), Is.True);
            Assert.That(migratedValue, Is.EqualTo("legacy-token"));
            Assert.That(PlayerPrefs.HasKey(CredentialKey), Is.False);
        }

        [Test]
        public void GetString_WhenSecureMigrationFails_KeepsLegacyCredential()
        {
            PlayerPrefs.SetString(CredentialKey, "legacy-token");
            PlayerPrefs.Save();
            _secureStore.FailWrites = true;
            LogAssert.Expect(
                LogType.Error,
                "After333 could not migrate an account credential to Fake secure storage.");

            var loadedValue = AccountCredentialStore.GetString(CredentialKey);

            Assert.That(loadedValue, Is.EqualTo("legacy-token"));
            Assert.That(_secureStore.TryGetString(CredentialKey, out _), Is.False);
            Assert.That(PlayerPrefs.GetString(CredentialKey), Is.EqualTo("legacy-token"));
        }

        [Test]
        public void GetString_WhenSecureReadBackVerificationFails_KeepsLegacyCredential()
        {
            PlayerPrefs.SetString(CredentialKey, "legacy-token");
            PlayerPrefs.Save();
            _secureStore.CorruptReadBack = true;
            LogAssert.Expect(
                LogType.Error,
                "After333 could not verify a migrated account credential in Fake secure storage.");

            var loadedValue = AccountCredentialStore.GetString(CredentialKey);

            Assert.That(loadedValue, Is.EqualTo("legacy-token"));
            Assert.That(PlayerPrefs.HasKey(CredentialKey), Is.True);
            Assert.That(PlayerPrefs.GetString(CredentialKey), Is.EqualTo("legacy-token"));
        }

        [Test]
        public void DeleteKey_RemovesSecureAndLegacyCopies()
        {
            _secureStore.TrySetString(CredentialKey, "secure-token");
            PlayerPrefs.SetString(CredentialKey, "legacy-token");

            AccountCredentialStore.DeleteKey(CredentialKey);

            Assert.That(_secureStore.TryGetString(CredentialKey, out _), Is.False);
            Assert.That(PlayerPrefs.HasKey(CredentialKey), Is.False);
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [Test]
        public void WindowsDpapiStore_RoundTripsEncryptedWithoutPlaintextOnDisk_AndRejectsCorruptionOrKeySwap()
        {
            _tempDpapiDirectory = Path.Combine(Path.GetTempPath(), "after333-dpapi-test-" + Guid.NewGuid().ToString("N"));
            var dpapi = new WindowsDpapiCredentialStore(_tempDpapiDirectory);
            AccountCredentialStore.SetStoreForTests(dpapi);

            const string token = "synthetic_dpapi_session_token_9f2a1c8b";
            AccountCredentialStore.SetString(CredentialKey, token);

            var filePath = dpapi.GetCredentialFilePath(CredentialKey);
            Assert.That(File.Exists(filePath), Is.True);
            var rawBytes = File.ReadAllBytes(filePath);
            var rawText = Encoding.UTF8.GetString(rawBytes);
            Assert.That(rawText.Contains(token), Is.False, "DPAPI credential file must not contain plaintext.");
            Assert.That(PlayerPrefs.HasKey(CredentialKey), Is.False);
            Assert.That(AccountCredentialStore.GetString(CredentialKey), Is.EqualTo(token));

            // Key-bound entropy prevents transplanting key A's ciphertext to key B.
            var secondaryPath = dpapi.GetCredentialFilePath(SecondaryKey);
            File.Copy(filePath, secondaryPath, overwrite: true);
            LogAssert.Expect(LogType.Error, "After333 Windows DPAPI credential decryption failed.");
            Assert.That(dpapi.TryGetString(SecondaryKey, out _), Is.False);

            // Corrupting a byte inside the ciphertext fails safely without throwing.
            rawBytes[rawBytes.Length - 1] ^= 0xFF;
            File.WriteAllBytes(filePath, rawBytes);
            LogAssert.Expect(LogType.Error, "After333 Windows DPAPI credential decryption failed.");
            Assert.That(AccountCredentialStore.GetString(CredentialKey), Is.Empty);

            // Truncated/invalid version file fails safely without throwing.
            File.WriteAllBytes(filePath, new byte[] { 99, 1, 2, 3 });
            LogAssert.Expect(LogType.Error, "After333 Windows DPAPI credential format is invalid.");
            Assert.That(AccountCredentialStore.GetString(CredentialKey), Is.Empty);
        }

        [Test]
        public void WindowsDpapiStore_MigratesLegacyPlaintext_AndHandlesLogoutAccountSwitchAndRelogin()
        {
            _tempDpapiDirectory = Path.Combine(Path.GetTempPath(), "after333-dpapi-flow-" + Guid.NewGuid().ToString("N"));
            var dpapi = new WindowsDpapiCredentialStore(_tempDpapiDirectory);
            AccountCredentialStore.SetStoreForTests(dpapi);

            var sessionKey = Project333ClientProfile.ToScopedPlayerPrefsKey("Project333.SessionToken");
            var refreshKey = Project333ClientProfile.ToScopedPlayerPrefsKey("Project333.RefreshToken");

            // 1) Legacy plaintext migration into DPAPI.
            PlayerPrefs.SetString(sessionKey, "legacy_session_a");
            PlayerPrefs.SetString(refreshKey, "legacy_refresh_a");
            PlayerPrefs.SetString(Project333ClientProfile.ToScopedPlayerPrefsKey("Project333.AccountKind"), "registered");
            PlayerPrefs.Save();

            Assert.That(AccountSessionState.LoadSavedLoginCredentials(), Is.True);
            Assert.That(AccountSessionState.SessionToken, Is.EqualTo("legacy_session_a"));
            Assert.That(AccountSessionState.RefreshToken, Is.EqualTo("legacy_refresh_a"));
            Assert.That(PlayerPrefs.HasKey(sessionKey), Is.False);
            Assert.That(PlayerPrefs.HasKey(refreshKey), Is.False);
            Assert.That(dpapi.TryGetString(sessionKey, out var migratedSession) && migratedSession == "legacy_session_a", Is.True);

            // 2) Account switch (Account A -> Account B via Google auth response).
            AccountSessionState.ApplyGoogleAuthResponse(new GoogleAuthResponse
            {
                SessionToken = "session_account_b",
                RefreshToken = "refresh_account_b",
                Account = new AuthAccountDto { Id = "account-b", DisplayName = "UserB", AccountKind = "registered" },
                Wallet = new WalletDto { Tickets = 3, ResourceGold = 100 }
            });
            Assert.That(PlayerPrefs.HasKey(sessionKey), Is.False);
            Assert.That(PlayerPrefs.HasKey(refreshKey), Is.False);
            Assert.That(AccountSessionState.LoadSavedLoginCredentials(), Is.True);
            Assert.That(AccountSessionState.SessionToken, Is.EqualTo("session_account_b"));
            Assert.That(AccountSessionState.RefreshToken, Is.EqualTo("refresh_account_b"));

            // 3) Logout clears DPAPI files and leaves no saved credentials.
            AccountSessionState.ClearSavedSession();
            Assert.That(dpapi.TryGetString(sessionKey, out _), Is.False);
            Assert.That(dpapi.TryGetString(refreshKey, out _), Is.False);
            Assert.That(AccountSessionState.LoadSavedLoginCredentials(), Is.False);

            // 4) Re-login stores fresh credentials cleanly in DPAPI.
            AccountSessionState.ApplyGoogleAuthResponse(new GoogleAuthResponse
            {
                SessionToken = "session_relogin_c",
                RefreshToken = "refresh_relogin_c",
                Account = new AuthAccountDto { Id = "account-c", DisplayName = "UserC", AccountKind = "registered" },
                Wallet = new WalletDto { Tickets = 4, ResourceGold = 200 }
            });
            Assert.That(AccountSessionState.LoadSavedLoginCredentials(), Is.True);
            Assert.That(AccountSessionState.SessionToken, Is.EqualTo("session_relogin_c"));
            Assert.That(AccountSessionState.RefreshToken, Is.EqualTo("refresh_relogin_c"));
        }
#endif

        private sealed class FakeSecureCredentialStore : IAccountCredentialStore
        {
            private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

            public string StorageName => "Fake secure storage";
            public bool IsSecure => true;
            public bool FailWrites { get; set; }
            public bool CorruptReadBack { get; set; }

            public bool TryGetString(string key, out string value)
            {
                if (!_values.TryGetValue(key, out value))
                {
                    return false;
                }

                if (CorruptReadBack)
                {
                    value = "corrupted-readback";
                }

                return true;
            }

            public bool TrySetString(string key, string value)
            {
                if (FailWrites)
                {
                    return false;
                }

                _values[key] = value;
                return true;
            }

            public bool TryDeleteKey(string key)
            {
                _values.Remove(key);
                return true;
            }

            public void Flush()
            {
            }
        }
    }
}
