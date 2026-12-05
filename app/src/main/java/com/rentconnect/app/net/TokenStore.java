package com.rentconnect.app.net;

import android.content.Context;
import android.content.SharedPreferences;
import android.util.Base64;

import com.rentconnect.app.Crypto;

import java.nio.charset.StandardCharsets;

public final class TokenStore {
    private TokenStore() {
    }

    private static SharedPreferences prefs;
    private static String cached;

    public static void init(Context c) {
        prefs = c.getSharedPreferences("rc_auth", Context.MODE_PRIVATE);
        try {
            String s = prefs.getString("t", null);
            if (s != null) {
                cached = new String(Crypto.decrypt(Base64.decode(s, Base64.NO_WRAP)), StandardCharsets.UTF_8);
            }
        } catch (Exception e) {
            cached = null;
        }
    }

    public static String get() {
        return cached;
    }

    public static void set(String token) {
        cached = token;
        try {
            byte[] enc = Crypto.encrypt(token.getBytes(StandardCharsets.UTF_8));
            prefs.edit().putString("t", Base64.encodeToString(enc, Base64.NO_WRAP)).apply();
        } catch (Exception ignored) {
        }
    }

    public static void clear() {
        cached = null;
        prefs.edit().remove("t").apply();
    }
}