package com.rentconnect.app;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.Context;
import android.hardware.Sensor;
import android.hardware.SensorEvent;
import android.hardware.SensorEventListener;
import android.hardware.SensorManager;
import android.os.Handler;
import android.os.Looper;
import android.view.Window;
import android.view.WindowManager;
import android.widget.Toast;

import com.rentconnect.app.model.Role;
import com.rentconnect.app.model.User;
import com.rentconnect.app.Store;

import java.util.ArrayList;

/**
 * - Cảm biến ánh sáng: phòng càng tối, màn hình càng tối (tối thiểu MIN_BRIGHTNESS).
 * - Cảm biến lắc: gợi ý báo sự cố khẩn cấp (chỉ hiện xác nhận, không tự gửi).
 */
final class SensorReporter implements SensorEventListener {
    // Ánh sáng (lux)
    private static final float FULL_LUX = 200f;        // từ mức này trở lên dùng độ sáng tối đa
    private static final float MIN_BRIGHTNESS = 0.2f;  // độ sáng thấp nhất khi phòng tối
    private static final float MIN_CHANGE = 0.05f;     // bỏ qua thay đổi nhỏ để tránh nhấp nháy

    // Lắc
    private static final float SHAKE_THRESHOLD = 25f;  // m/s², lực bình thường khoảng 9.8
    private static final int SHAKE_COUNT = 3;
    private static final long SHAKE_WINDOW_MS = 1_500L;
    private static final long SPIKE_DEBOUNCE_MS = 150L;
    private static final long PROMPT_COOLDOWN_MS = 30 * 60_000L;

    private final Activity activity;
    private final SensorManager sensorManager;
    private final Sensor light;
    private final Sensor accel;
    private final Handler main = new Handler(Looper.getMainLooper());

    private float appliedBrightness = -1f;  // -1 = theo hệ thống
    private int spikeCount = 0;
    private long firstSpikeTs = 0L;
    private long lastSpikeTs = 0L;
    private boolean dialogOpen = false;
    private long lastPromptTs = 0L;

    SensorReporter(Activity activity) {
        this.activity = activity;
        sensorManager = (SensorManager) activity.getSystemService(Context.SENSOR_SERVICE);
        light = sensorManager.getDefaultSensor(Sensor.TYPE_LIGHT);           // có thể null
        accel = sensorManager.getDefaultSensor(Sensor.TYPE_ACCELEROMETER);   // có thể null
    }

    void start() {
        if (light != null) sensorManager.registerListener(this, light, SensorManager.SENSOR_DELAY_NORMAL, main);
        if (accel != null) sensorManager.registerListener(this, accel, SensorManager.SENSOR_DELAY_GAME, main);
    }

    void stop() {
        sensorManager.unregisterListener(this);
        restoreBrightness();
        spikeCount = 0;
    }

    @Override
    public void onSensorChanged(SensorEvent e) {
        if (e.sensor.getType() == Sensor.TYPE_LIGHT) {
            onLight(e.values[0]);
        } else if (e.sensor.getType() == Sensor.TYPE_ACCELEROMETER) {
            onAccel(e.values);
        }
    }

    @Override
    public void onAccuracyChanged(Sensor sensor, int accuracy) {
    }

    // ---------- ánh sáng ----------
    /** Phòng càng tối, màn hình càng tối: 0 lux → MIN_BRIGHTNESS, từ FULL_LUX lux trở lên → sáng tối đa. */
    private void onLight(float lux) {
        float level = Math.max(MIN_BRIGHTNESS, Math.min(1f, lux / FULL_LUX));
        if (appliedBrightness >= 0 && Math.abs(level - appliedBrightness) < MIN_CHANGE) return;
        setBrightness(level);
    }

    private void setBrightness(float level) {
        if (activity.isFinishing()) return;
        Window w = activity.getWindow();
        WindowManager.LayoutParams lp = w.getAttributes();
        lp.screenBrightness = level;
        w.setAttributes(lp);
        appliedBrightness = level;
    }

    private void restoreBrightness() {
        if (appliedBrightness >= 0) setBrightness(-1f);
    }

    // ---------- lắc ----------
    /** Đếm các cú giật mạnh; đủ SHAKE_COUNT lần trong SHAKE_WINDOW_MS thì coi là lắc. */
    private void onAccel(float[] v) {
        float mag = (float) Math.sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]);
        if (mag < SHAKE_THRESHOLD) return;
        long now = System.currentTimeMillis();
        if (now - lastSpikeTs < SPIKE_DEBOUNCE_MS) return; // một cú lắc tạo nhiều mẫu liên tiếp
        if (spikeCount == 0 || now - firstSpikeTs > SHAKE_WINDOW_MS) {
            firstSpikeTs = now;
            spikeCount = 0;
        }
        lastSpikeTs = now;
        spikeCount++;
        if (spikeCount >= SHAKE_COUNT) {
            spikeCount = 0;
            prompt();
        }
    }

    private boolean eligible() {
        User me = Store.me();
        return me != null && me.role == Role.TENANT && Store.activeContractOfTenant(me.id) != null;
    }

    private void prompt() {
        if (dialogOpen || activity.isFinishing() || !eligible()) return;
        if (System.currentTimeMillis() - lastPromptTs < PROMPT_COOLDOWN_MS) return;
        dialogOpen = true;
        new AlertDialog.Builder(activity)
                .setTitle("Phát hiện lắc điện thoại")
                .setMessage("Bạn muốn báo sự cố khẩn cấp cho chủ trọ?")
                .setPositiveButton("Báo ngay", (d, w) -> send())
                .setNegativeButton("Bỏ qua", null)
                .setOnDismissListener(d -> {
                    dialogOpen = false;
                    lastPromptTs = System.currentTimeMillis();
                })
                .show();
    }

    private void send() {
        Store.createTicket("Khác", "Rất gấp", "Người thuê lắc điện thoại để báo sự cố khẩn cấp.",
                new ArrayList<>(),
                (id, err) -> Toast.makeText(activity,
                        err != null ? err : "Đã gửi báo sự cố cho chủ trọ.", Toast.LENGTH_LONG).show());
    }
}