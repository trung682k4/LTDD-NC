package com.rentconnect.app.net;

import android.content.Context;

import com.google.gson.JsonObject;
import com.google.gson.JsonParser;
import com.rentconnect.app.BuildConfig;

import java.util.concurrent.TimeUnit;

import okhttp3.OkHttpClient;
import okhttp3.Request;
import okhttp3.ResponseBody;
import okhttp3.logging.HttpLoggingInterceptor;
import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;
import retrofit2.Retrofit;
import retrofit2.converter.gson.GsonConverterFactory;

public final class ApiClient {
    private ApiClient() {
    }

    public static final String NETWORK_ERROR = "Không kết nối được máy chủ. Vui lòng kiểm tra mạng và thử lại.";

    /** error == null nghĩa là thành công (giống quy ước String-lỗi của Store cũ). */
    public interface Done { void onDone(String error); }

    public interface Result<T> { void onResult(T value, String error); }

    /** Được Store gán để đưa người dùng về màn hình đăng nhập khi token hết hạn. */
    public static Runnable onUnauthorized;

    private static ApiService api;

    public static void init(Context ctx) {
        TokenStore.init(ctx);
        OkHttpClient.Builder b = new OkHttpClient.Builder()
                .connectTimeout(15, TimeUnit.SECONDS)
                .readTimeout(30, TimeUnit.SECONDS)
                .writeTimeout(30, TimeUnit.SECONDS)
                .addInterceptor(chain -> {
                    Request.Builder rb = chain.request().newBuilder();
                    String t = TokenStore.get();
                    if (t != null) rb.header("Authorization", "Bearer " + t);
                    return chain.proceed(rb.build());
                });
        if (BuildConfig.DEBUG) {
            HttpLoggingInterceptor log = new HttpLoggingInterceptor();
            log.setLevel(HttpLoggingInterceptor.Level.BASIC);   // không log body để khỏi lộ mật khẩu/token
            b.addInterceptor(log);
        }
        api = new Retrofit.Builder()
                .baseUrl(BuildConfig.API_BASE_URL)
                .client(b.build())
                .addConverterFactory(GsonConverterFactory.create())
                .build()
                .create(ApiService.class);
    }

    public static ApiService api() {
        return api;
    }

    public static <T> void run(Call<T> call, Result<T> cb) {
        call.enqueue(new Callback<T>() {
            @Override
            public void onResponse(Call<T> c, Response<T> r) {
                if (r.isSuccessful()) {
                    cb.onResult(r.body(), null);
                    return;
                }
                if (r.code() == 401 && TokenStore.get() != null) {
                    TokenStore.clear();
                    if (onUnauthorized != null) onUnauthorized.run();
                    cb.onResult(null, "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.");
                    return;
                }
                cb.onResult(null, errorOf(r));
            }

            @Override
            public void onFailure(Call<T> c, Throwable t) {
                cb.onResult(null, NETWORK_ERROR);
            }
        });
    }

    private static String errorOf(Response<?> r) {
        try (ResponseBody eb = r.errorBody()) {
            if (eb != null) {
                JsonObject o = JsonParser.parseString(eb.string()).getAsJsonObject();
                if (o.has("error")) return o.get("error").getAsString();
            }
        } catch (Exception ignored) {
        }
        return "Lỗi máy chủ (" + r.code() + ").";
    }
}