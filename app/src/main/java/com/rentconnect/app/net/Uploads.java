package com.rentconnect.app.net;

import java.io.File;
import java.util.ArrayList;
import java.util.List;

import okhttp3.MediaType;
import okhttp3.MultipartBody;
import okhttp3.RequestBody;

public final class Uploads {
    private Uploads() {
    }

    public static void uploadAll(List<String> paths, ApiClient.Result<List<String>> cb) {
        next(paths == null ? new ArrayList<String>() : new ArrayList<>(paths), 0, new ArrayList<String>(), cb);
    }

    private static void next(List<String> in, int i, List<String> out, ApiClient.Result<List<String>> cb) {
        if (i >= in.size()) {
            cb.onResult(out, null);
            return;
        }
        String p = in.get(i);
        if (p.startsWith("http")) {
            out.add(p);
            next(in, i + 1, out, cb);
            return;
        }
        File f = new File(p);
        RequestBody body = RequestBody.create(f, MediaType.parse("image/jpeg"));
        MultipartBody.Part part = MultipartBody.Part.createFormData("file", f.getName(), body);
        ApiClient.run(ApiClient.api().upload(part), (r, err) -> {
            if (err != null || r == null) {
                cb.onResult(null, err != null ? err : "Tải ảnh thất bại.");
                return;
            }
            out.add(r.url);
            next(in, i + 1, out, cb);
        });
    }
}