package com.rentconnect.app;

import android.content.Context;
import android.content.SharedPreferences;

import com.google.gson.Gson;
import com.google.gson.reflect.TypeToken;
import com.rentconnect.app.model.AppState;
import com.rentconnect.app.model.Contract;
import com.rentconnect.app.model.ContractStatus;
import com.rentconnect.app.model.Invoice;
import com.rentconnect.app.model.InvoiceStatus;
import com.rentconnect.app.model.LogEntry;
import com.rentconnect.app.model.Message;
import com.rentconnect.app.model.MeterReading;
import com.rentconnect.app.model.Notif;
import com.rentconnect.app.model.Role;
import com.rentconnect.app.model.Room;
import com.rentconnect.app.model.RoomStatus;
import com.rentconnect.app.model.SupportTicket;
import com.rentconnect.app.model.Ticket;
import com.rentconnect.app.model.TicketStatus;
import com.rentconnect.app.model.User;
import com.rentconnect.app.model.Viewing;
import com.rentconnect.app.model.ViewingStatus;
import com.rentconnect.app.net.ApiClient;
import com.rentconnect.app.net.TokenStore;
import com.rentconnect.app.net.Uploads;

import java.io.File;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.file.Files;
import java.time.LocalDate;
import java.time.format.DateTimeFormatter;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Collections;
import java.util.Comparator;
import java.util.HashMap;
import java.util.HashSet;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.function.Consumer;

import retrofit2.Call;

/**
 * Kho dữ liệu phía app: giữ snapshot (cache) tải từ Back-End qua GET /api/sync.
 * Hàm đọc chạy đồng bộ trên cache; hàm ghi gọi API (bất đồng bộ) rồi tải lại snapshot.
 * Nghiệp vụ và kiểm tra quyền nằm ở server (RentConnect.Api).
 */
public final class Store {
    private Store() {
    }

    /** Được gọi sau mỗi lần dữ liệu / trạng thái đăng nhập / trạng thái mạng thay đổi. */
    public interface Listener {
        void onStoreChanged();
    }

    /** Bộ lọc tìm phòng (P03). */
    public static final class Filter {
        public String keyword = "";
        public String province = "";
        public String district = "";
        public long minPrice = 0;
        public long maxPrice = Long.MAX_VALUE;
        public int minArea = 0;
        public Set<String> amenities = new HashSet<>();
    }

    private static final List<Listener> listeners = new CopyOnWriteArrayList<>();
    private static Context appCtx;
    private static final Gson gson = new Gson();

    private static AppState state = new AppState();
    private static String currentUserId = null;
    private static boolean netOnline = true;
    private static boolean forceOffline = false;

    /** Mã OTP demo (server chỉ trả OTP ở môi trường Development). */
    private static String lastOtp = "";
    private static String pendingContact = null;

    private static String lastSnapshot = "";
    private static Consumer<String> errorHandler;

    // ---------- listener ----------
    public static void addListener(Listener l) {
        if (!listeners.contains(l)) listeners.add(l);
    }

    public static void removeListener(Listener l) {
        listeners.remove(l);
    }

    private static void fireChanged() {
        for (Listener l : listeners) l.onStoreChanged();
    }

    /** Hàm void cũ (markPaid, sendMessage, …) báo lỗi qua handler này (MainActivity gán để hiện Toast). */
    public static void setErrorHandler(Consumer<String> h) {
        errorHandler = h;
    }

    // ---------- trạng thái truy cập ----------
    public static AppState state() {
        return state;
    }

    public static String currentUserId() {
        return currentUserId;
    }

    public static String lastOtp() {
        return lastOtp;
    }

    public static boolean isNetOnline() {
        return netOnline;
    }

    public static void setNetOnline(boolean v) {
        netOnline = v;
        fireChanged();
    }

    public static boolean isForceOffline() {
        return forceOffline;
    }

    public static void setForceOffline(boolean v) {
        forceOffline = v;
        fireChanged();
    }

    public static boolean isOnline() {
        return netOnline && !forceOffline;
    }

    // ---------- khởi tạo / đồng bộ ----------
    public static void init(Context ctx) {
        appCtx = ctx.getApplicationContext() != null ? ctx.getApplicationContext() : ctx;
        ApiClient.init(appCtx);
        ApiClient.onUnauthorized = () -> {
            currentUserId = null;
            state = new AppState();
            lastSnapshot = "";
            fireChanged();
        };
        loadQueue();
        fireChanged();
    }

    /** Tải lại snapshot từ server. Chỉ báo UI khi dữ liệu thực sự đổi (tránh làm mới form khi polling). */
    public static void refresh(ApiClient.Done cb) {
        ApiClient.run(ApiClient.api().sync(), (snap, err) -> {
            if (err == null && snap != null) {
                String h = gson.toJson(snap);
                boolean changed = !h.equals(lastSnapshot);
                lastSnapshot = h;
                state = snap;
                if (changed) fireChanged();
            }
            if (cb != null) cb.onDone(err);
        });
    }

    /** POST không cần dữ liệu trả về → tải lại snapshot để cache và UI cập nhật. */
    private static void mutate(Call<Void> call, ApiClient.Done cb) {
        ApiClient.run(call, (v, err) -> {
            if (err != null) {
                cb.onDone(err);
                return;
            }
            refresh(cb);
        });
    }

    private static ApiClient.Done silent() {
        return e -> {
            if (e != null && errorHandler != null) errorHandler.accept(e);
        };
    }

    private static Map<String, String> map(String... kv) {
        Map<String, String> m = new HashMap<>();
        for (int i = 0; i + 1 < kv.length; i += 2) m.put(kv[i], kv[i + 1]);
        return m;
    }

    private static SharedPreferences prefs() {
        return appCtx.getSharedPreferences("rc_prefs", Context.MODE_PRIVATE);
    }

    private static String lower(String s) {
        return s.toLowerCase(Locale.ROOT);
    }

    private static boolean isBlank(String s) {
        return s == null || s.trim().isEmpty();
    }

    // ---------- tra cứu (đọc từ cache) ----------
    public static User user(String id) {
        if (id == null) return null;
        for (User u : state.users) if (u.id.equals(id)) return u;
        return null;
    }

    public static User me() {
        return user(currentUserId);
    }

    public static Room room(String id) {
        if (id == null) return null;
        for (Room r : state.rooms) if (r.id.equals(id)) return r;
        return null;
    }

    public static Contract contract(String id) {
        if (id == null) return null;
        for (Contract c : state.contracts) if (c.id.equals(id)) return c;
        return null;
    }

    public static Invoice invoice(String id) {
        if (id == null) return null;
        for (Invoice i : state.invoices) if (i.id.equals(id)) return i;
        return null;
    }

    public static Ticket ticket(String id) {
        if (id == null) return null;
        for (Ticket t : state.tickets) if (t.id.equals(id)) return t;
        return null;
    }

    public static SupportTicket support(String id) {
        if (id == null) return null;
        for (SupportTicket s : state.supports) if (s.id.equals(id)) return s;
        return null;
    }

    public static Contract activeContractOfTenant(String tenantId) {
        Contract found = null;
        for (Contract c : state.contracts) {
            if (c.tenantId.equals(tenantId) && c.status == ContractStatus.ACTIVE) found = c;
        }
        return found;
    }

    public static Contract activeContractOfRoom(String roomId) {
        Contract found = null;
        for (Contract c : state.contracts) {
            if (c.roomId.equals(roomId) && c.status == ContractStatus.ACTIVE) found = c;
        }
        return found;
    }

    // ---------- P01: tài khoản & phân quyền ----------
    public static void startRegister(String name, String idNumber, String contact, String password, Role role,
                                     ApiClient.Done cb) {
        Map<String, String> b = map("name", name, "idNumber", idNumber, "contact", contact.trim(),
                "password", password, "role", role.name());
        ApiClient.run(ApiClient.api().register(b), (r, err) -> {
            if (err != null) {
                cb.onDone(err);
                return;
            }
            pendingContact = lower(contact.trim());
            lastOtp = (r != null && r.otp != null) ? r.otp : "";
            if (!lastOtp.isEmpty()) Notifier.show(appCtx, 9001, "Mã xác thực RentConnect của bạn: " + lastOtp);
            fireChanged();
            cb.onDone(null);
        });
    }

    public static void verifyOtp(String code, ApiClient.Done cb) {
        if (pendingContact == null) {
            cb.onDone("Phiên đăng ký đã hết hạn, vui lòng đăng ký lại.");
            return;
        }
        ApiClient.run(ApiClient.api().verifyOtp(map("contact", pendingContact, "code", code)), (v, err) -> {
            if (err == null) {
                pendingContact = null;
                lastOtp = "";
                fireChanged();
            }
            cb.onDone(err);
        });
    }

    public static void login(String contact, String password, ApiClient.Done cb) {
        ApiClient.run(ApiClient.api().login(map("contact", contact.trim(), "password", password)), (r, err) -> {
            if (err != null || r == null) {
                cb.onDone(err != null ? err : "Đăng nhập thất bại.");
                return;
            }
            TokenStore.set(r.token);
            currentUserId = r.userId;
            prefs().edit().putString("bio_user", r.userId).apply();
            lastSnapshot = "";
            refresh(e -> {
                if (e != null) {
                    currentUserId = null;
                    TokenStore.clear();
                } else {
                    syncPending();
                }
                cb.onDone(e);
            });
        });
    }

    /** Thay cho biometricUser() == null ở LoginFragment. */
    public static boolean hasBiometricSession() {
        return TokenStore.get() != null && prefs().getString("bio_user", null) != null;
    }

    public static void loginBiometric(ApiClient.Done cb) {
        String uid = prefs().getString("bio_user", null);
        if (TokenStore.get() == null || uid == null) {
            cb.onDone("Hãy đăng nhập bằng mật khẩu một lần để bật vân tay/khuôn mặt.");
            return;
        }
        currentUserId = uid;
        lastSnapshot = "";
        refresh(e -> {
            if (e != null) currentUserId = null;
            else syncPending();
            cb.onDone(e);
        });
    }

    public static void logout() {
        currentUserId = null;
        state = new AppState();
        lastSnapshot = "";
        fireChanged();   // token được giữ để mở khóa bằng sinh trắc học; muốn chặt hơn thì gọi TokenStore.clear()
    }

    public static void updateBank(String bankName, String bin, String acc) {
        mutate(ApiClient.api().updateBank(map("bankName", bankName, "bankBin", bin, "bankAcc", acc)), silent());
    }

    // ---------- thông báo ----------
    public static List<Notif> myNotifs() {
        List<Notif> out = new ArrayList<>();
        for (Notif n : state.notifs) if (n.userId.equals(currentUserId)) out.add(n);
        Collections.sort(out, (a, b) -> Long.compare(b.ts, a.ts));
        return out;
    }

    public static int unreadCount() {
        int c = 0;
        for (Notif n : state.notifs) if (n.userId.equals(currentUserId) && !n.read) c++;
        return c;
    }

    public static void markAllRead() {
        if (currentUserId == null) return;
        mutate(ApiClient.api().markAllRead(), silent());
    }

    // ---------- P02: đăng tin & kiểm duyệt ----------
    public static void submitRoom(Room r, ApiClient.Done cb) {
        Uploads.uploadAll(r.images, (urls, err) -> {
            if (err != null) {
                cb.onDone(err);
                return;
            }
            r.images = urls;
            mutate(ApiClient.api().submitRoom(r), cb);
        });
    }

    public static void moderate(String roomId, RoomStatus status, String note) {
        mutate(ApiClient.api().moderate(roomId,
                map("status", status.name(), "note", note == null ? "" : note)), silent());
    }

    public static void moderate(String roomId, RoomStatus status) {
        moderate(roomId, status, "");
    }

    public static List<Room> roomsOf(String ownerId) {
        List<Room> out = new ArrayList<>();
        for (Room r : state.rooms) if (r.ownerId.equals(ownerId)) out.add(r);
        Collections.sort(out, (a, b) -> Long.compare(b.createdAt, a.createdAt));
        return out;
    }

    // ---------- P03: tìm kiếm, lọc (chạy trên cache; server đã lọc phòng còn trống) ----------
    private static final class Scored {
        final Room room;
        final int score;

        Scored(Room room, int score) {
            this.room = room;
            this.score = score;
        }
    }

    public static List<Room> search(Filter f) {
        String kw = lower(f.keyword.trim());
        List<Scored> scored = new ArrayList<>();
        for (Room r : state.rooms) {
            if (r.status != RoomStatus.ACTIVE || activeContractOfRoom(r.id) != null) continue;
            if (!isBlank(f.province) && !r.province.equals(f.province)) continue;
            if (!isBlank(f.district) && !r.district.equals(f.district)) continue;
            if (r.rent < f.minPrice || r.rent > f.maxPrice) continue;
            if (r.area < f.minArea) continue;
            if (!r.amenities.containsAll(f.amenities)) continue;
            int score = 0;
            if (!kw.isEmpty()) {
                String hay = lower(r.title + " " + r.getFullAddress());
                for (String w : kw.split(" ")) {
                    if (!isBlank(w) && hay.contains(w)) score++;
                }
                if (score == 0) continue;
            }
            scored.add(new Scored(r, score));
        }
        Collections.sort(scored, new Comparator<Scored>() {
            @Override
            public int compare(Scored a, Scored b) {
                if (a.score != b.score) return Integer.compare(b.score, a.score);
                return Long.compare(b.room.createdAt, a.room.createdAt);
            }
        });
        List<Room> out = new ArrayList<>();
        for (Scored s : scored) out.add(s.room);
        return out;
    }

    // ---------- P04: đặt lịch xem phòng ----------
    public static final List<String> SLOTS = Collections.unmodifiableList(Arrays.asList(
            "08:00 - 09:00", "09:00 - 10:00", "10:00 - 11:00", "14:00 - 15:00", "15:00 - 16:00", "16:00 - 17:00"));

    public static void bookViewing(String roomId, String date, String slot, String phone, String note,
                                   ApiClient.Done cb) {
        if (currentUserId == null) {
            cb.onDone("Chưa đăng nhập.");
            return;
        }
        mutate(ApiClient.api().bookViewing(map("roomId", roomId, "date", date, "slot", slot,
                "phone", phone, "note", note == null ? "" : note)), cb);
    }

    public static void respondViewing(String id, ViewingStatus status, String response) {
        mutate(ApiClient.api().respondViewing(id,
                map("status", status.name(), "response", response == null ? "" : response)), silent());
    }

    public static void respondViewing(String id, ViewingStatus status) {
        respondViewing(id, status, "");
    }

    public static List<Viewing> viewingsFor(User user) {
        List<Viewing> out = new ArrayList<>();
        for (Viewing v : state.viewings) {
            switch (user.role) {
                case TENANT:
                    if (v.tenantId.equals(user.id)) out.add(v);
                    break;
                case LANDLORD:
                    Room r = room(v.roomId);
                    if (r != null && r.ownerId.equals(user.id)) out.add(v);
                    break;
                default:
                    out.add(v);
            }
        }
        Collections.sort(out, (a, b) -> Long.compare(b.createdAt, a.createdAt));
        return out;
    }

    // ---------- P05: chat & hỗ trợ ----------
    public static void sendMessage(String toId, String text) {
        if (currentUserId == null || isBlank(text)) return;
        mutate(ApiClient.api().sendMessage(map("toId", toId, "text", text.trim())), silent());
    }

    public static List<Message> thread(String a, String b) {
        List<Message> out = new ArrayList<>();
        for (Message m : state.messages) {
            if ((m.fromId.equals(a) && m.toId.equals(b)) || (m.fromId.equals(b) && m.toId.equals(a))) out.add(m);
        }
        Collections.sort(out, (x, y) -> Long.compare(x.ts, y.ts));
        return out;
    }

    public static List<String> partners(String me) {
        List<Message> mine = new ArrayList<>();
        for (Message m : state.messages) if (m.fromId.equals(me) || m.toId.equals(me)) mine.add(m);
        Collections.sort(mine, (x, y) -> Long.compare(y.ts, x.ts));
        Set<String> out = new LinkedHashSet<>();
        for (Message m : mine) out.add(m.fromId.equals(me) ? m.toId : m.fromId);
        return new ArrayList<>(out);
    }

    public static void createSupport(String content, List<String> attachments, ApiClient.Done cb) {
        if (currentUserId == null) {
            cb.onDone("Chưa đăng nhập.");
            return;
        }
        if (isBlank(content)) {
            cb.onDone("Vui lòng nhập nội dung yêu cầu.");
            return;
        }
        Uploads.uploadAll(attachments, (urls, err) -> {
            if (err != null) {
                cb.onDone(err);
                return;
            }
            Map<String, Object> b = new HashMap<>();
            b.put("content", content.trim());
            b.put("attachments", urls);
            mutate(ApiClient.api().createSupport(b), cb);
        });
    }

    public static void replySupport(String id, String text) {
        if (isBlank(text)) return;
        mutate(ApiClient.api().replySupport(id, map("text", text.trim())), silent());
    }

    // ---------- P06: hợp đồng ----------
    private static final DateTimeFormatter DMY = DateTimeFormatter.ofPattern("dd/MM/yyyy");

    /** @return ngày hợp lệ hoặc null nếu sai định dạng dd/MM/yyyy. */
    public static LocalDate parseDate(String s) {
        try {
            return LocalDate.parse(s.trim(), DMY);
        } catch (Exception e) {
            return null;
        }
    }

    public static String fmtDate(LocalDate d) {
        return d.format(DMY);
    }

    public static void createContract(String roomId, String tenantId, String start, String end, long rent,
                                      long deposit, int cycle, int billingDay, String terms, ApiClient.Done cb) {
        if (currentUserId == null) {
            cb.onDone("Chưa đăng nhập.");
            return;
        }
        Map<String, Object> b = new HashMap<>();
        b.put("roomId", roomId);
        b.put("tenantId", tenantId);
        b.put("start", start == null ? "" : start.trim());
        b.put("end", end == null ? "" : end.trim());
        b.put("rent", rent);
        b.put("deposit", deposit);
        b.put("cycleMonths", cycle);
        b.put("billingDay", billingDay);
        b.put("terms", terms == null ? "" : terms.trim());
        mutate(ApiClient.api().createContract(b), cb);
    }

    public static void confirmContract(String id) {
        mutate(ApiClient.api().confirmContract(id), silent());
    }

    public static List<Contract> contractsFor(User user) {
        List<Contract> out = new ArrayList<>();
        for (Contract c : state.contracts) {
            switch (user.role) {
                case TENANT:
                    if (c.tenantId.equals(user.id)) out.add(c);
                    break;
                case LANDLORD:
                    if (c.landlordId.equals(user.id)) out.add(c);
                    break;
                default:
                    out.add(c);
            }
        }
        Collections.sort(out, (a, b) -> Long.compare(b.createdAt, a.createdAt));
        return out;
    }

    // ---------- P07: ghi nhận điện nước (offline-first, hàng đợi cục bộ) ----------
    private static final List<MeterReading> queue = new ArrayList<>();
    private static boolean syncing = false;

    private static void loadQueue() {
        queue.clear();
        List<MeterReading> l = gson.fromJson(prefs().getString("pending_readings", "[]"),
                new TypeToken<List<MeterReading>>() {
                }.getType());
        if (l != null) queue.addAll(l);
    }

    private static void saveQueue() {
        prefs().edit().putString("pending_readings", gson.toJson(queue)).apply();
    }

    private static List<MeterReading> allReadings(String roomId) {
        List<MeterReading> out = new ArrayList<>();
        for (MeterReading m : state.readings) if (m.roomId.equals(roomId)) out.add(m);
        for (MeterReading m : queue) if (m.roomId.equals(roomId)) out.add(m);
        return out;
    }

    public static String currentPeriod() {
        return LocalDate.now().format(DateTimeFormatter.ofPattern("MM/yyyy"));
    }

    public static MeterReading lastReading(String roomId) {
        MeterReading best = null;
        for (MeterReading m : allReadings(roomId)) if (best == null || m.ts > best.ts) best = m;
        return best;
    }

    public static List<MeterReading> readingsOf(String roomId) {
        List<MeterReading> out = allReadings(roomId);
        Collections.sort(out, (a, b) -> Long.compare(b.ts, a.ts));
        return out;
    }

    public static int pendingCount() {
        return queue.size();
    }

    public static void submitReading(String roomId, Integer elecNew, Integer waterNew, String elecPhoto,
                                     String waterPhoto, ApiClient.Done cb) {
        MeterReading last = lastReading(roomId);
        int eo = last != null ? last.elecNew : 0;
        int wo = last != null ? last.waterNew : 0;
        if (elecNew == null || waterNew == null) {
            cb.onDone("Vui lòng nhập chỉ số điện và nước mới.");
            return;
        }
        if (elecNew < eo) {
            cb.onDone("Chỉ số điện mới (" + elecNew + ") nhỏ hơn chỉ số cũ (" + eo + ").");
            return;
        }
        if (waterNew < wo) {
            cb.onDone("Chỉ số nước mới (" + waterNew + ") nhỏ hơn chỉ số cũ (" + wo + ").");
            return;
        }
        if (isBlank(elecPhoto) || isBlank(waterPhoto)) {
            cb.onDone("Vui lòng chụp ảnh công tơ điện và nước làm minh chứng.");
            return;
        }
        String period = currentPeriod();
        for (MeterReading m : allReadings(roomId)) {
            if (m.period.equals(period)) {
                cb.onDone("Phòng đã được chốt chỉ số kỳ " + period + ".");
                return;
            }
        }
        queue.add(new MeterReading("", roomId, period, eo, elecNew, wo, waterNew, elecPhoto, waterPhoto,
                System.currentTimeMillis(), false));
        saveQueue();
        fireChanged();
        if (isOnline()) syncPending();
        cb.onDone(null);   // offline-first: ghi nhận ngay, đồng bộ sau
    }

    /** Đẩy các bản ghi trong hàng đợi lên server khi có mạng. */
    public static void syncPending() {
        if (!isOnline() || syncing || queue.isEmpty() || currentUserId == null) return;
        syncing = true;
        pushNext(0);
    }

    private static void pushNext(int okCount) {
        if (queue.isEmpty()) {
            syncing = false;
            refresh(null);
            if (okCount > 0) {
                Notifier.show(appCtx, 9101, "Đã đồng bộ " + okCount + " bản ghi điện nước lưu ngoại tuyến.");
            }
            return;
        }
        MeterReading r = queue.get(0);
        Uploads.uploadAll(Arrays.asList(r.elecPhoto, r.waterPhoto), (urls, upErr) -> {
            if (upErr != null) {
                stopSync(okCount);
                return;
            }
            Map<String, Object> b = new HashMap<>();
            b.put("roomId", r.roomId);
            b.put("elecNew", r.elecNew);
            b.put("waterNew", r.waterNew);
            b.put("elecPhoto", urls.get(0));
            b.put("waterPhoto", urls.get(1));
            b.put("period", r.period);
            b.put("ts", r.ts);
            ApiClient.run(ApiClient.api().submitReading(b), (v, err) -> {
                if (ApiClient.NETWORK_ERROR.equals(err)) {   // lỗi mạng: giữ lại, thử sau
                    stopSync(okCount);
                    return;
                }
                queue.remove(0);
                saveQueue();
                if (err != null) Notifier.show(appCtx, 9100, "Không đồng bộ được bản ghi điện nước: " + err);
                pushNext(err == null ? okCount + 1 : okCount);
            });
        });
    }

    private static void stopSync(int okCount) {
        syncing = false;
        if (okCount > 0) refresh(null);
        fireChanged();
    }

    // ---------- P08: hóa đơn & thanh toán ----------
    public static void issueInvoice(String id, long adjust, String reason, ApiClient.Done cb) {
        Map<String, Object> b = new HashMap<>();
        b.put("adjust", adjust);
        b.put("reason", reason == null ? "" : reason.trim());
        mutate(ApiClient.api().issueInvoice(id, b), cb);
    }

    public static void markPaid(String id) {
        mutate(ApiClient.api().markPaid(id), silent());
    }

    private static long firstTs(List<LogEntry> history) {
        return history.isEmpty() ? 0L : history.get(0).ts;
    }

    public static List<Invoice> invoicesFor(User user) {
        List<Invoice> out = new ArrayList<>();
        for (Invoice i : state.invoices) {
            switch (user.role) {
                case TENANT:
                    if (i.tenantId.equals(user.id) && i.status != InvoiceStatus.DRAFT) out.add(i);
                    break;
                case LANDLORD:
                    if (i.landlordId.equals(user.id)) out.add(i);
                    break;
                default:
                    out.add(i);
            }
        }
        Collections.sort(out, (a, b) -> Long.compare(firstTs(b.history), firstTs(a.history)));
        return out;
    }

    // ---------- P09: sự cố ----------
    public static final List<String> CATEGORIES =
            Collections.unmodifiableList(Arrays.asList("Điện", "Nước", "Nội thất", "Kết cấu", "Khác"));
    public static final List<String> PRIORITIES =
            Collections.unmodifiableList(Arrays.asList("Bình thường", "Gấp", "Rất gấp"));

    /** cb nhận (id phiếu, lỗi); id == null khi có lỗi. */
    public static void createTicket(String category, String priority, String desc, List<String> photos,
                                    ApiClient.Result<String> cb) {
        if (currentUserId == null) {
            cb.onResult(null, "Chưa đăng nhập.");
            return;
        }
        if (isBlank(desc)) {
            cb.onResult(null, "Vui lòng mô tả tình trạng sự cố.");
            return;
        }
        Uploads.uploadAll(photos, (urls, err) -> {
            if (err != null) {
                cb.onResult(null, err);
                return;
            }
            Map<String, Object> b = new HashMap<>();
            b.put("category", category);
            b.put("priority", priority);
            b.put("desc", desc.trim());
            b.put("photos", urls);
            ApiClient.run(ApiClient.api().createTicket(b), (r, e) -> {
                if (e != null) {
                    cb.onResult(null, e);
                    return;
                }
                String id = r != null ? r.id : null;
                refresh(x -> cb.onResult(id, null));
            });
        });
    }

    public static void setTicketStatus(String id, TicketStatus status) {
        mutate(ApiClient.api().setTicketStatus(id, map("status", status.name())), silent());
    }

    public static List<Ticket> ticketsFor(User user) {
        List<Ticket> out = new ArrayList<>();
        for (Ticket t : state.tickets) {
            switch (user.role) {
                case TENANT:
                    if (t.tenantId.equals(user.id)) out.add(t);
                    break;
                case LANDLORD:
                    if (t.landlordId.equals(user.id)) out.add(t);
                    break;
                default:
                    out.add(t);
            }
        }
        Collections.sort(out, (a, b) -> Long.compare(firstTs(b.history), firstTs(a.history)));
        return out;
    }

    // ---------- tiện ích quản trị ----------
    public static void generateMock() {
        mutate(ApiClient.api().generateMock(), silent());
    }

    /** Sao chép ảnh (từ Uri stream) vào bộ nhớ riêng của app, trả về đường dẫn tuyệt đối. */
    public static String fileCopy(InputStream in) throws IOException {
        File f = new File(appCtx.getFilesDir(), "img_" + System.currentTimeMillis() + ".jpg");
        try (InputStream input = in; OutputStream out = Files.newOutputStream(f.toPath())) {
            byte[] buf = new byte[8192];
            int n;
            while ((n = input.read(buf)) > 0) out.write(buf, 0, n);
        }
        return f.getAbsolutePath();
    }
}