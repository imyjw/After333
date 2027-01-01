using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Project333.Runtime.Application.Accounts
{
    public interface IAccountCredentialStore
    {
        string StorageName { get; }
        bool IsSecure { get; }
        bool TryGetString(string key, out string value);
        bool TrySetString(string key, string value);
        bool TryDeleteKey(string key);
        void Flush();
    }

    public enum AccountCredentialStorageKind
    {
        AndroidKeystore,
        IosKeychain,
        WindowsDpapi,
        PlayerPrefsDevelopment
    }

    public static class AccountCredentialStore
    {
        private static IAccountCredentialStore _store = CreatePlatformStore();

        public static string ActiveStorageName => _store.StorageName;
        public static bool IsUsingSecureStorage => _store.IsSecure;

        public static AccountCredentialStorageKind ResolveStorageKindForPlatform(
            bool isAndroidPlayer,
            bool isIosPlayer,
            bool isEditor)
        {
            return ResolveStorageKindForPlatform(
                isAndroidPlayer,
                isIosPlayer,
                isWindowsStandalonePlayer: false,
                isEditor);
        }

        public static AccountCredentialStorageKind ResolveStorageKindForPlatform(
            bool isAndroidPlayer,
            bool isIosPlayer,
            bool isWindowsStandalonePlayer,
            bool isEditor)
        {
            if (!isEditor && isAndroidPlayer)
            {
                return AccountCredentialStorageKind.AndroidKeystore;
            }

            if (!isEditor && isIosPlayer)
            {
                return AccountCredentialStorageKind.IosKeychain;
            }

            if (!isEditor && isWindowsStandalonePlayer)
            {
                return AccountCredentialStorageKind.WindowsDpapi;
            }

            return AccountCredentialStorageKind.PlayerPrefsDevelopment;
        }

        public static bool IsDevelopmentStorageAllowedInCurrentBuild
        {
            get
            {
#if (UNITY_ANDROID || UNITY_IOS || UNITY_STANDALONE_WIN) && !UNITY_EDITOR
                return false;
#else
                return true;
#endif
            }
        }

        public static string GetString(string key)
        {
            ValidateKey(key);
            if (_store.TryGetString(key, out var value))
            {
                return value ?? string.Empty;
            }

            if (!_store.IsSecure || !PlayerPrefs.HasKey(key))
            {
                return string.Empty;
            }

            var legacyValue = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(legacyValue))
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                return string.Empty;
            }

            if (_store.TrySetString(key, legacyValue))
            {
                _store.Flush();
                if (_store.TryGetString(key, out var verifiedValue) &&
                    string.Equals(verifiedValue, legacyValue, StringComparison.Ordinal))
                {
                    PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.Save();
                    ClientSecurityLog.LogDev($"After333 migrated a saved account credential to {_store.StorageName}.");
                }
                else
                {
                    Debug.LogError($"After333 could not verify a migrated account credential in {_store.StorageName}.");
                }
            }
            else
            {
                Debug.LogError($"After333 could not migrate an account credential to {_store.StorageName}.");
            }

            return legacyValue;
        }

        public static void SetString(string key, string value)
        {
            ValidateKey(key);
            if (string.IsNullOrEmpty(value))
            {
                DeleteKey(key);
                return;
            }

            if (!_store.TrySetString(key, value))
            {
                Debug.LogError($"After333 could not save an account credential to {_store.StorageName}.");
                return;
            }

            _store.Flush();
            if (_store.IsSecure && PlayerPrefs.HasKey(key))
            {
                if (_store.TryGetString(key, out var verifiedValue) &&
                    string.Equals(verifiedValue, value, StringComparison.Ordinal))
                {
                    PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.Save();
                }
                else
                {
                    Debug.LogError($"After333 could not verify a saved account credential in {_store.StorageName}.");
                }
            }
        }

        public static void DeleteKey(string key)
        {
            ValidateKey(key);
            if (!_store.TryDeleteKey(key))
            {
                Debug.LogWarning($"After333 could not delete an account credential from {_store.StorageName}.");
            }

            _store.Flush();
            if (_store.IsSecure && PlayerPrefs.HasKey(key))
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        public static void Flush()
        {
            _store.Flush();
        }

#if UNITY_INCLUDE_TESTS
        public static void SetStoreForTests(IAccountCredentialStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public static void ResetStoreForTests()
        {
            _store = CreatePlatformStore();
        }
#endif

        private static IAccountCredentialStore CreatePlatformStore()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidKeystoreCredentialStore();
#elif UNITY_IOS && !UNITY_EDITOR
            return new IosKeychainCredentialStore();
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            return new WindowsDpapiCredentialStore();
#else
            return new PlayerPrefsAccountCredentialStore();
#endif
        }

        private static void ValidateKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Credential key cannot be empty.", nameof(key));
            }
        }
    }

#if (!UNITY_ANDROID && !UNITY_IOS && !UNITY_STANDALONE_WIN) || UNITY_EDITOR
    internal sealed class PlayerPrefsAccountCredentialStore : IAccountCredentialStore
    {
        public string StorageName => "PlayerPrefs development storage";
        public bool IsSecure => false;

        public bool TryGetString(string key, out string value)
        {
            if (!PlayerPrefs.HasKey(key))
            {
                value = string.Empty;
                return false;
            }

            value = PlayerPrefs.GetString(key, string.Empty);
            return true;
        }

        public bool TrySetString(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            return true;
        }

        public bool TryDeleteKey(string key)
        {
            PlayerPrefs.DeleteKey(key);
            return true;
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }
    }
#endif

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    public sealed class WindowsDpapiCredentialStore : IAccountCredentialStore
    {
        private const byte FormatVersion = 1;
        private const string EntropyPrefix = "After333.WindowsDpapi.CurrentUser.v1:";
        // CurrentUser scope (no CRYPTPROTECT_LOCAL_MACHINE flag) with UI suppressed.
        private const int CryptProtectUiForbidden = 0x1;

        private readonly string _storageDirectory;

        public WindowsDpapiCredentialStore()
            : this(ResolveDefaultStorageDirectory())
        {
        }

        public WindowsDpapiCredentialStore(string storageDirectory)
        {
            if (string.IsNullOrWhiteSpace(storageDirectory))
            {
                throw new ArgumentException("Storage directory cannot be empty.", nameof(storageDirectory));
            }

            _storageDirectory = storageDirectory;
        }

        public string StorageName => "Windows DPAPI (CurrentUser)";
        public bool IsSecure => true;
        public string StorageDirectory => _storageDirectory;

        public string GetCredentialFilePath(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Credential key cannot be empty.", nameof(key));
            }

            return Path.Combine(_storageDirectory, ComputeKeyFileName(key));
        }

        public bool TryGetString(string key, out string value)
        {
            value = string.Empty;
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            var path = GetCredentialFilePath(key);
            if (!File.Exists(path))
            {
                return false;
            }

            byte[] payload = null;
            byte[] plainBytes = null;
            try
            {
                payload = File.ReadAllBytes(path);
                if (payload.Length <= 1 || payload[0] != FormatVersion)
                {
                    Debug.LogError("After333 Windows DPAPI credential format is invalid.");
                    return false;
                }

                var encrypted = new byte[payload.Length - 1];
                Buffer.BlockCopy(payload, 1, encrypted, 0, encrypted.Length);
                var entropy = BuildEntropy(key);
                if (!TryUnprotectBytes(encrypted, entropy, out plainBytes))
                {
                    Debug.LogError("After333 Windows DPAPI credential decryption failed.");
                    return false;
                }

                value = Encoding.UTF8.GetString(plainBytes);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"After333 Windows DPAPI credential read failed ({ex.GetType().Name}).");
                value = string.Empty;
                return false;
            }
            finally
            {
                if (plainBytes != null)
                {
                    Array.Clear(plainBytes, 0, plainBytes.Length);
                }
            }
        }

        public bool TrySetString(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key) || value == null)
            {
                return false;
            }

            byte[] plainBytes = null;
            string tempPath = null;
            try
            {
                Directory.CreateDirectory(_storageDirectory);
                plainBytes = Encoding.UTF8.GetBytes(value);
                var entropy = BuildEntropy(key);
                if (!TryProtectBytes(plainBytes, entropy, out var encrypted))
                {
                    Debug.LogError("After333 Windows DPAPI credential encryption failed.");
                    return false;
                }

                var payload = new byte[1 + encrypted.Length];
                payload[0] = FormatVersion;
                Buffer.BlockCopy(encrypted, 0, payload, 1, encrypted.Length);

                var targetPath = GetCredentialFilePath(key);
                tempPath = targetPath + ".tmp." + Guid.NewGuid().ToString("N");
                using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(payload, 0, payload.Length);
                    stream.Flush(flushToDisk: true);
                }

                if (File.Exists(targetPath))
                {
                    File.Replace(tempPath, targetPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(tempPath, targetPath);
                }

                tempPath = null;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"After333 Windows DPAPI credential write failed ({ex.GetType().Name}).");
                return false;
            }
            finally
            {
                if (plainBytes != null)
                {
                    Array.Clear(plainBytes, 0, plainBytes.Length);
                }

                if (!string.IsNullOrEmpty(tempPath))
                {
                    try
                    {
                        if (File.Exists(tempPath))
                        {
                            File.Delete(tempPath);
                        }
                    }
                    catch
                    {
                    }
                }
            }
        }

        public bool TryDeleteKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            try
            {
                var path = GetCredentialFilePath(key);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"After333 Windows DPAPI credential delete failed ({ex.GetType().Name}).");
                return false;
            }
        }

        public void Flush()
        {
        }

        private static string ResolveDefaultStorageDirectory()
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localAppData))
            {
                localAppData = UnityEngine.Application.persistentDataPath;
            }

            return Path.Combine(localAppData, "After333", "SecureCredentials");
        }

        private static string ComputeKeyFileName(string key)
        {
            using (var sha = SHA256.Create())
            {
                var digest = sha.ComputeHash(Encoding.UTF8.GetBytes(key));
                return BitConverter.ToString(digest).Replace("-", string.Empty).ToLowerInvariant() + ".dpapi";
            }
        }

        private static byte[] BuildEntropy(string key)
        {
            return Encoding.UTF8.GetBytes(EntropyPrefix + key);
        }

        private static bool TryProtectBytes(byte[] plainBytes, byte[] entropy, out byte[] encryptedBytes)
        {
            encryptedBytes = null;
            var inputBlob = default(DataBlob);
            var entropyBlob = default(DataBlob);
            var outputBlob = default(DataBlob);
            try
            {
                inputBlob = AllocateBlob(plainBytes);
                entropyBlob = AllocateBlob(entropy);
                if (!CryptProtectData(
                        ref inputBlob,
                        "After333AccountCredential",
                        ref entropyBlob,
                        IntPtr.Zero,
                        IntPtr.Zero,
                        CryptProtectUiForbidden,
                        out outputBlob))
                {
                    return false;
                }

                if (outputBlob.cbData <= 0 || outputBlob.pbData == IntPtr.Zero)
                {
                    return false;
                }

                encryptedBytes = new byte[outputBlob.cbData];
                Marshal.Copy(outputBlob.pbData, encryptedBytes, 0, outputBlob.cbData);
                return true;
            }
            finally
            {
                FreeAllocatedBlob(ref inputBlob, zeroMemory: true);
                FreeAllocatedBlob(ref entropyBlob, zeroMemory: false);
                FreeLocalBlob(ref outputBlob, zeroMemory: false);
            }
        }

        private static bool TryUnprotectBytes(byte[] encryptedBytes, byte[] entropy, out byte[] plainBytes)
        {
            plainBytes = null;
            var inputBlob = default(DataBlob);
            var entropyBlob = default(DataBlob);
            var outputBlob = default(DataBlob);
            try
            {
                inputBlob = AllocateBlob(encryptedBytes);
                entropyBlob = AllocateBlob(entropy);
                if (!CryptUnprotectData(
                        ref inputBlob,
                        IntPtr.Zero,
                        ref entropyBlob,
                        IntPtr.Zero,
                        IntPtr.Zero,
                        CryptProtectUiForbidden,
                        out outputBlob))
                {
                    return false;
                }

                if (outputBlob.cbData < 0 || (outputBlob.cbData > 0 && outputBlob.pbData == IntPtr.Zero))
                {
                    return false;
                }

                plainBytes = new byte[outputBlob.cbData];
                if (outputBlob.cbData > 0)
                {
                    Marshal.Copy(outputBlob.pbData, plainBytes, 0, outputBlob.cbData);
                }

                return true;
            }
            finally
            {
                FreeAllocatedBlob(ref inputBlob, zeroMemory: false);
                FreeAllocatedBlob(ref entropyBlob, zeroMemory: false);
                FreeLocalBlob(ref outputBlob, zeroMemory: true);
            }
        }

        private static DataBlob AllocateBlob(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return default(DataBlob);
            }

            var ptr = Marshal.AllocHGlobal(bytes.Length);
            Marshal.Copy(bytes, 0, ptr, bytes.Length);
            return new DataBlob { cbData = bytes.Length, pbData = ptr };
        }

        private static void FreeAllocatedBlob(ref DataBlob blob, bool zeroMemory)
        {
            if (blob.pbData == IntPtr.Zero)
            {
                return;
            }

            if (zeroMemory && blob.cbData > 0)
            {
                var zeros = new byte[blob.cbData];
                Marshal.Copy(zeros, 0, blob.pbData, zeros.Length);
            }

            Marshal.FreeHGlobal(blob.pbData);
            blob.pbData = IntPtr.Zero;
            blob.cbData = 0;
        }

        private static void FreeLocalBlob(ref DataBlob blob, bool zeroMemory)
        {
            if (blob.pbData == IntPtr.Zero)
            {
                return;
            }

            if (zeroMemory && blob.cbData > 0)
            {
                var zeros = new byte[blob.cbData];
                Marshal.Copy(zeros, 0, blob.pbData, zeros.Length);
            }

            LocalFree(blob.pbData);
            blob.pbData = IntPtr.Zero;
            blob.cbData = 0;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DataBlob
        {
            public int cbData;
            public IntPtr pbData;
        }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptProtectData(
            ref DataBlob pDataIn,
            string szDataDescr,
            ref DataBlob pOptionalEntropy,
            IntPtr pvReserved,
            IntPtr pPromptStruct,
            int dwFlags,
            out DataBlob pDataOut);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptUnprotectData(
            ref DataBlob pDataIn,
            IntPtr ppszDataDescr,
            ref DataBlob pOptionalEntropy,
            IntPtr pvReserved,
            IntPtr pPromptStruct,
            int dwFlags,
            out DataBlob pDataOut);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr LocalFree(IntPtr hMem);
    }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
    internal sealed class AndroidKeystoreCredentialStore : IAccountCredentialStore
    {
        private const string PluginClassName = "com.after333.security.After333SecureCredentialStore";
        private AndroidJavaClass _plugin;

        public string StorageName => "Android Keystore";
        public bool IsSecure => true;

        public bool TryGetString(string key, out string value)
        {
            try
            {
                value = Plugin.CallStatic<string>("getString", key);
                return value != null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"After333 Android Keystore read failed: {ex.Message}");
                value = string.Empty;
                return false;
            }
        }

        public bool TrySetString(string key, string value)
        {
            try
            {
                return Plugin.CallStatic<bool>("setString", key, value);
            }
            catch (Exception ex)
            {
                Debug.LogError($"After333 Android Keystore write failed: {ex.Message}");
                return false;
            }
        }

        public bool TryDeleteKey(string key)
        {
            try
            {
                return Plugin.CallStatic<bool>("deleteKey", key);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"After333 Android Keystore delete failed: {ex.Message}");
                return false;
            }
        }

        public void Flush()
        {
        }

        private AndroidJavaClass Plugin =>
            _plugin ?? (_plugin = new AndroidJavaClass(PluginClassName));
    }
#endif

#if UNITY_IOS && !UNITY_EDITOR
    internal sealed class IosKeychainCredentialStore : IAccountCredentialStore
    {
        public string StorageName => "iOS Keychain";
        public bool IsSecure => true;

        public bool TryGetString(string key, out string value)
        {
            var pointer = After333SecureCredentialGet(key);
            if (pointer == IntPtr.Zero)
            {
                value = string.Empty;
                return false;
            }

            try
            {
                value = Marshal.PtrToStringAnsi(pointer) ?? string.Empty;
                return true;
            }
            finally
            {
                After333SecureCredentialFree(pointer);
            }
        }

        public bool TrySetString(string key, string value)
        {
            return After333SecureCredentialSet(key, value) != 0;
        }

        public bool TryDeleteKey(string key)
        {
            return After333SecureCredentialDelete(key) != 0;
        }

        public void Flush()
        {
        }

        [DllImport("__Internal")]
        private static extern IntPtr After333SecureCredentialGet(string key);

        [DllImport("__Internal")]
        private static extern int After333SecureCredentialSet(string key, string value);

        [DllImport("__Internal")]
        private static extern int After333SecureCredentialDelete(string key);

        [DllImport("__Internal")]
        private static extern void After333SecureCredentialFree(IntPtr pointer);
    }
#endif
}
