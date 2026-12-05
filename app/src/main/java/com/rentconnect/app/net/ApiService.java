package com.rentconnect.app.net;

import com.rentconnect.app.model.AppState;
import com.rentconnect.app.model.Room;

import java.util.Map;

import okhttp3.MultipartBody;
import retrofit2.Call;
import retrofit2.http.Body;
import retrofit2.http.GET;
import retrofit2.http.Multipart;
import retrofit2.http.POST;
import retrofit2.http.PUT;
import retrofit2.http.Part;
import retrofit2.http.Path;

public interface ApiService {
    class LoginResp { public String token; public String userId; }
    class RegisterResp { public String otp; }
    class UrlResp { public String url; }
    class IdResp { public String id; }

    @POST("api/auth/login")      Call<LoginResp> login(@Body Map<String, String> b);
    @POST("api/auth/register")   Call<RegisterResp> register(@Body Map<String, String> b);
    @POST("api/auth/verify-otp") Call<Void> verifyOtp(@Body Map<String, String> b);

    @GET("api/sync")             Call<AppState> sync();

    @PUT("api/me/bank")                      Call<Void> updateBank(@Body Map<String, String> b);
    @POST("api/notifications/read-all")      Call<Void> markAllRead();
    @POST("api/rooms")                       Call<Void> submitRoom(@Body Room room);
    @POST("api/rooms/{id}/moderate")         Call<Void> moderate(@Path("id") String id, @Body Map<String, String> b);
    @POST("api/viewings")                    Call<Void> bookViewing(@Body Map<String, String> b);
    @POST("api/viewings/{id}/respond")       Call<Void> respondViewing(@Path("id") String id, @Body Map<String, String> b);
    @POST("api/messages")                    Call<Void> sendMessage(@Body Map<String, String> b);
    @POST("api/supports")                    Call<Void> createSupport(@Body Map<String, Object> b);
    @POST("api/supports/{id}/reply")         Call<Void> replySupport(@Path("id") String id, @Body Map<String, String> b);
    @POST("api/contracts")                   Call<Void> createContract(@Body Map<String, Object> b);
    @POST("api/contracts/{id}/confirm")      Call<Void> confirmContract(@Path("id") String id);
    @POST("api/readings")                    Call<Void> submitReading(@Body Map<String, Object> b);
    @POST("api/invoices/{id}/issue")         Call<Void> issueInvoice(@Path("id") String id, @Body Map<String, Object> b);
    @POST("api/invoices/{id}/paid")          Call<Void> markPaid(@Path("id") String id);
    @POST("api/tickets")                     Call<IdResp> createTicket(@Body Map<String, Object> b);
    @POST("api/tickets/{id}/status")         Call<Void> setTicketStatus(@Path("id") String id, @Body Map<String, String> b);
    @POST("api/admin/mock")                  Call<Void> generateMock();

    @Multipart @POST("api/files")            Call<UrlResp> upload(@Part MultipartBody.Part file);
}