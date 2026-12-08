// ============================================================================
// WebGL（抖音小游戏）平台的 Firebase 桩实现（Stub）
//
// Firebase Unity SDK 不支持 WebGL 平台，其 DLL 不参与 WebGL 编译，
// 导致 GameServices / AnalyticsController / RemoteConfigController /
// GRemoteConfig 编译报 CS0246。
//
// 本文件只在 UNITY_WEBGL 下编译，提供与 Firebase 相同命名空间和签名的空实现：
//  - 让 WebGL 构建可以编译通过；
//  - 运行时全部走代码中的默认值（RemoteConfig 拉取返回空、埋点上报为空操作）。
// 真机 Android/iOS 构建不受影响（本文件不参与编译，仍使用真 Firebase）。
// ============================================================================
#if UNITY_WEBGL

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Firebase
{
    public enum DependencyStatus
    {
        Available,
        UnavailableOther,
        UnavailableUpdate,
        UnavailableDeprecated
    }

    public static class FirebaseApp
    {
        public static Task<DependencyStatus> CheckAndFixDependenciesAsync()
        {
            return Task.FromResult(DependencyStatus.UnavailableOther);
        }
    }
}

namespace Firebase.Crashlytics
{
    // WebGL 平台无需 Crashlytics，仅提供命名空间使 using 编译通过
}

namespace Firebase.Analytics
{
    public struct Parameter
    {
        public Parameter(string name, string value) { }
        public Parameter(string name, long value) { }
        public Parameter(string name, double value) { }
        public Parameter(string name, int value) { }
    }

    public static class FirebaseAnalytics
    {
        public static void LogEvent(string eventName) { }

        public static void LogEvent(string eventName, params Parameter[] parameters) { }

        public static void SetUserProperty(string name, string value) { }
    }
}

namespace Firebase.RemoteConfig
{
    public enum LastFetchStatus
    {
        Success,
        Failure,
        Pending
    }

    public enum FetchFailureReason
    {
        Error,
        Throttled
    }

    public class ConfigInfo
    {
        public LastFetchStatus LastFetchStatus { get { return LastFetchStatus.Failure; } }
        public FetchFailureReason LastFetchFailureReason { get { return FetchFailureReason.Error; } }
        public DateTime ThrottledEndTime { get { return DateTime.MinValue; } }
        public DateTime FetchTime { get { return DateTime.MinValue; } }
    }

    public class ConfigValue
    {
        public string StringValue { get { return string.Empty; } }
        public bool BooleanValue { get { return false; } }
        public long LongValue { get { return 0L; } }
        public double DoubleValue { get { return 0d; } }
    }

    public class FirebaseRemoteConfig
    {
        public static readonly FirebaseRemoteConfig DefaultInstance = new FirebaseRemoteConfig();

        public IEnumerable<string> Keys
        {
            get { yield break; }
        }

        public ConfigInfo Info
        {
            get { return new ConfigInfo(); }
        }

        public ConfigValue GetValue(string key)
        {
            return new ConfigValue();
        }

        public Task FetchAsync(TimeSpan timeout)
        {
            return Task.CompletedTask;
        }

        public Task FetchAsync()
        {
            return Task.CompletedTask;
        }

        public Task FetchAndActivateAsync()
        {
            return Task.CompletedTask;
        }

        public Task ActivateAsync()
        {
            return Task.CompletedTask;
        }
    }
}

// 注意：Firebase.Extensions 命名空间工程中已有真实实现（TaskExtension，可在 WebGL 编译），
// 此处不要提供 ContinueWithOnMainThread 桩，否则会产生 CS0121 二义性调用错误。

#endif
