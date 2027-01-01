package com.after333.security;

import android.app.Activity;
import android.content.Context;
import android.os.Build;

import com.unity3d.player.UnityPlayer;

import java.lang.reflect.InvocationHandler;
import java.lang.reflect.InvocationTargetException;
import java.lang.reflect.Method;
import java.lang.reflect.Proxy;
import java.util.concurrent.ConcurrentHashMap;

/**
 * Reflection-isolated Google Play Integrity Standard API bridge for Unity.
 *
 * - Compatible with Google official Play Integrity library:
 *   implementation 'com.google.android.play:integrity:1.7.0'
 * - Uses Standard API:
 *   IntegrityManagerFactory.createStandard(context)
 *   -> prepareIntegrityToken(PrepareIntegrityTokenRequest) [cached per cloudProjectNumber]
 *   -> StandardIntegrityTokenProvider.request(StandardIntegrityTokenRequest.setRequestHash(hash))
 * - Supports compatibility builds without the SDK. Missing classes report sdk_not_installed.
 * - Never logs raw integrity tokens.
 */
public final class After333PlayIntegrity {
    private static final String INTEGRITY_FACTORY_CLASS =
        "com.google.android.play.core.integrity.IntegrityManagerFactory";
    // Reflect through the public API. Play's concrete builder/task classes can be package-private.
    private static final String STANDARD = "com.google.android.play.core.integrity.StandardIntegrityManager";
    private static final String PREPARE_REQUEST_CLASS =
        STANDARD + "$PrepareIntegrityTokenRequest";
    private static final String TOKEN_REQUEST_CLASS =
        STANDARD + "$StandardIntegrityTokenRequest";
    private static final String ON_SUCCESS_LISTENER_CLASS =
        "com.google.android.gms.tasks.OnSuccessListener";
    private static final String ON_FAILURE_LISTENER_CLASS =
        "com.google.android.gms.tasks.OnFailureListener";

    private static final ConcurrentHashMap<Long, Object> CACHED_PROVIDERS =
        new ConcurrentHashMap<>();

    private After333PlayIntegrity() {
    }

    public static void requestStandardToken(
        long cloudProjectNumber,
        String requestHash,
        String requestId,
        String callbackObjectName) {
        if (isBlank(requestId) || isBlank(callbackObjectName)) {
            return;
        }

        if (cloudProjectNumber <= 0L) {
            sendError(callbackObjectName, requestId, "cloud_project_number_invalid");
            return;
        }

        if (isBlank(requestHash)) {
            sendError(callbackObjectName, requestId, "empty_request_hash");
            return;
        }

        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.LOLLIPOP) {
            sendError(callbackObjectName, requestId, "android_version_unsupported");
            return;
        }

        Activity activity = UnityPlayer.currentActivity;
        if (activity == null) {
            sendError(callbackObjectName, requestId, "activity_unavailable");
            return;
        }

        Context appContext = activity.getApplicationContext();
        activity.runOnUiThread(() -> executeStandardRequest(
            appContext,
            cloudProjectNumber,
            requestHash,
            requestId,
            callbackObjectName));
    }

    private static void executeStandardRequest(
        Context context,
        long cloudProjectNumber,
        String requestHash,
        String requestId,
        String callbackObjectName) {
        try {
            ClassLoader loader = After333PlayIntegrity.class.getClassLoader();
            Class<?> factoryClass = Class.forName(INTEGRITY_FACTORY_CLASS, false, loader);
            Class<?> onSuccessClass = Class.forName(ON_SUCCESS_LISTENER_CLASS, false, loader);
            Class<?> onFailureClass = Class.forName(ON_FAILURE_LISTENER_CLASS, false, loader);

            Object cachedProvider = CACHED_PROVIDERS.get(cloudProjectNumber);
            if (cachedProvider != null) {
                requestWithProvider(
                    loader,
                    cachedProvider,
                    cloudProjectNumber,
                    requestHash,
                    requestId,
                    callbackObjectName,
                    onSuccessClass,
                    onFailureClass);
                return;
            }

            Method createStandard = factoryClass.getMethod("createStandard", Context.class);
            Object standardManager = createStandard.invoke(null, context);

            Class<?> prepareReqClass = Class.forName(PREPARE_REQUEST_CLASS, false, loader);
            Object prepareBuilder = prepareReqClass.getMethod("builder").invoke(null);
            Class<?> prepareBuilderType = Class.forName(PREPARE_REQUEST_CLASS + "$Builder", false, loader);
            prepareBuilderType.getMethod("setCloudProjectNumber", long.class)
                .invoke(prepareBuilder, cloudProjectNumber);
            Object prepareRequest = prepareBuilderType.getMethod("build").invoke(prepareBuilder);

            Object prepareTask = Class.forName(STANDARD, false, loader)
                .getMethod("prepareIntegrityToken", prepareReqClass)
                .invoke(standardManager, prepareRequest);

            attachTaskListeners(
                loader,
                prepareTask,
                onSuccessClass,
                onFailureClass,
                provider -> {
                    if (provider == null) {
                        sendError(callbackObjectName, requestId, "provider_prepare_empty");
                        return;
                    }
                    CACHED_PROVIDERS.put(cloudProjectNumber, provider);
                    requestWithProvider(
                        loader,
                        provider,
                        cloudProjectNumber,
                        requestHash,
                        requestId,
                        callbackObjectName,
                        onSuccessClass,
                        onFailureClass);
                },
                failure -> sendError(callbackObjectName, requestId, classifyThrowable(failure)));
        } catch (ClassNotFoundException e) {
            sendError(callbackObjectName, requestId, "sdk_not_installed");
        } catch (Throwable throwable) {
            sendError(callbackObjectName, requestId, classifyThrowable(throwable));
        }
    }

    private static void requestWithProvider(
        ClassLoader loader,
        Object provider,
        long cloudProjectNumber,
        String requestHash,
        String requestId,
        String callbackObjectName,
        Class<?> onSuccessClass,
        Class<?> onFailureClass) {
        try {
            Class<?> tokenReqClass = Class.forName(TOKEN_REQUEST_CLASS, false, loader);
            Object tokenBuilder = tokenReqClass.getMethod("builder").invoke(null);
            Class<?> tokenBuilderType = Class.forName(TOKEN_REQUEST_CLASS + "$Builder", false, loader);
            tokenBuilderType.getMethod("setRequestHash", String.class)
                .invoke(tokenBuilder, requestHash);
            Object tokenRequest = tokenBuilderType.getMethod("build").invoke(tokenBuilder);

            Object tokenTask = Class.forName(STANDARD + "$StandardIntegrityTokenProvider", false, loader)
                .getMethod("request", tokenReqClass)
                .invoke(provider, tokenRequest);

            attachTaskListeners(
                loader,
                tokenTask,
                onSuccessClass,
                onFailureClass,
                tokenResponse -> {
                    try {
                        if (tokenResponse == null) {
                            sendError(callbackObjectName, requestId, "empty_token");
                            return;
                        }
                        Object rawToken = Class.forName(STANDARD + "$StandardIntegrityToken", false, loader).getMethod("token").invoke(tokenResponse);
                        String token = rawToken instanceof String ? (String) rawToken : null;
                        if (isBlank(token)) {
                            sendError(callbackObjectName, requestId, "empty_token");
                            return;
                        }
                        UnityPlayer.UnitySendMessage(
                            callbackObjectName,
                            "OnPlayIntegrityTokenReceived",
                            requestId + "\n" + token);
                    } catch (Throwable t) {
                        sendError(callbackObjectName, requestId, classifyThrowable(t));
                    }
                },
                failure -> {
                    // Evict cached provider if token provider expired or was invalidated.
                    CACHED_PROVIDERS.remove(cloudProjectNumber, provider);
                    sendError(callbackObjectName, requestId, classifyThrowable(failure));
                });
        } catch (Throwable throwable) {
            CACHED_PROVIDERS.remove(cloudProjectNumber, provider);
            sendError(callbackObjectName, requestId, classifyThrowable(throwable));
        }
    }

    private interface ResultConsumer {
        void accept(Object value);
    }

    private interface ErrorConsumer {
        void accept(Throwable error);
    }

    private static void attachTaskListeners(
        ClassLoader loader,
        Object task,
        Class<?> onSuccessClass,
        Class<?> onFailureClass,
        ResultConsumer onSuccess,
        ErrorConsumer onFailure) throws Exception {
        Object successProxy = Proxy.newProxyInstance(
            loader,
            new Class<?>[]{onSuccessClass},
            new InvocationHandler() {
                @Override
                public Object invoke(Object proxy, Method method, Object[] args) {
                    if ("onSuccess".equals(method.getName())) {
                        onSuccess.accept(args != null && args.length > 0 ? args[0] : null);
                    }
                    return null;
                }
            });

        Object failureProxy = Proxy.newProxyInstance(
            loader,
            new Class<?>[]{onFailureClass},
            new InvocationHandler() {
                @Override
                public Object invoke(Object proxy, Method method, Object[] args) {
                    if ("onFailure".equals(method.getName())) {
                        Throwable err = args != null && args.length > 0 && args[0] instanceof Throwable
                            ? (Throwable) args[0]
                            : null;
                        onFailure.accept(err);
                    }
                    return null;
                }
            });

        Class<?> taskType = Class.forName("com.google.android.gms.tasks.Task", false, loader);
        taskType.getMethod("addOnSuccessListener", onSuccessClass).invoke(task, successProxy);
        taskType.getMethod("addOnFailureListener", onFailureClass).invoke(task, failureProxy);
    }

    private static String classifyThrowable(Throwable throwable) {
        if (throwable == null) {
            return "unknown_error";
        }
        if (throwable instanceof InvocationTargetException && throwable.getCause() != null) {
            throwable = throwable.getCause();
        }
        if (throwable instanceof ClassNotFoundException || throwable instanceof NoClassDefFoundError) {
            return "sdk_not_installed";
        }
        try {
            Method getErrorCode = throwable.getClass().getMethod("getErrorCode");
            Object result = getErrorCode.invoke(throwable);
            if (result instanceof Integer) {
                return mapStandardIntegrityErrorCode((Integer) result);
            }
        } catch (Throwable ignored) {
            // Not a StandardIntegrityException; fall back to generic error code.
        }
        return "native_exception";
    }

    private static String mapStandardIntegrityErrorCode(int code) {
        switch (code) {
            case -1: return "api_not_available";
            case -2: return "play_store_not_found";
            case -3: return "network_error";
            case -5: return "app_not_installed";
            case -6: return "play_services_not_found";
            case -7: return "app_uid_mismatch";
            case -8: return "too_many_requests";
            case -9: return "cannot_bind_to_service";
            case -12: return "google_server_unavailable";
            case -14: return "play_store_version_outdated";
            case -15: return "play_services_version_outdated";
            case -16: return "cloud_project_number_invalid";
            case -17: return "request_hash_too_long";
            case -18: return "client_transient_error";
            case -19: return "integrity_token_provider_invalid";
            case -100: return "internal_error";
            default: return "play_integrity_error_" + Math.abs(code);
        }
    }

    private static void sendError(String callbackObjectName, String requestId, String errorCode) {
        if (isBlank(callbackObjectName)) {
            return;
        }
        UnityPlayer.UnitySendMessage(
            callbackObjectName,
            "OnPlayIntegrityError",
            safeValue(requestId) + "\n" + safeValue(errorCode));
    }

    private static String safeValue(String value) {
        return value == null ? "" : value;
    }

    private static boolean isBlank(String value) {
        return value == null || value.trim().isEmpty();
    }
}
