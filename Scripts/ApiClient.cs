using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public enum ApiStatus
{
    Success,
    ConnectionError,
    ProtocolError
}

public class ApiResult<T>
{
    public ApiStatus Status;
    public long ResponseCode;
    public string Error;
    public T Data;

    public bool IsSuccess => Status == ApiStatus.Success;
}

/// <summary>
/// File DUY NHẤT trong Unity được phép dùng UnityWebRequest.
/// Địa chỉ API cấu hình tại một nơi: BaseUrl.
/// </summary>
public class ApiClient
{
    // GameApi chạy cổng 5263 theo launchSettings/appsettings hiện tại.
    public const string BaseUrl = "http://localhost:5263";
    private const int TimeoutSeconds = 10;

    public IEnumerator Login(string username, string password, Action<ApiResult<LoginResponse>> done)
    {
        var body = new LoginRequest { username = username, password = password };
        yield return Send<LoginResponse>("/api/auth/login", "POST", JsonUtility.ToJson(body), null, false, done);
    }

    public IEnumerator GetMe(string token, Action<ApiResult<AccountDto>> done)
    {
        yield return Send<AccountDto>("/api/accounts/me", "GET", null, token, false, done);
    }

    public IEnumerator GetClasses(Action<ApiResult<ClassList>> done)
    {
        yield return Send<ClassList>("/api/classes", "GET", null, null, true, done);
    }

    public IEnumerator GetCharacters(string token, Action<ApiResult<CharacterList>> done)
    {
        yield return Send<CharacterList>("/api/characters", "GET", null, token, true, done);
    }

    public IEnumerator CreateCharacter(string token, string name, int classId, Action<ApiResult<CharacterDto>> done)
    {
        var body = new CreateCharacterRequest { name = name, classId = classId };
        yield return Send<CharacterDto>("/api/characters", "POST", JsonUtility.ToJson(body), token, false, done);
    }

    public IEnumerator LevelUp(string token, int characterId, Action<ApiResult<CharacterDto>> done)
    {
        yield return Send<CharacterDto>($"/api/characters/{characterId}/level-up", "POST", null, token, false, done);
    }

    private IEnumerator Send<T>(string path, string method, string json, string token, bool wrapArray, Action<ApiResult<T>> done)
    {
        var request = new UnityWebRequest(BaseUrl + path, method);
        try
        {
            if (!string.IsNullOrEmpty(json))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            }

            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "application/json");
            if (!string.IsNullOrEmpty(token))
            {
                request.SetRequestHeader("Authorization", "Bearer " + token);
            }
            request.timeout = TimeoutSeconds;

            yield return request.SendWebRequest();

            var result = new ApiResult<T> { ResponseCode = request.responseCode };

            if (request.result == UnityWebRequest.Result.ConnectionError)
            {
                result.Status = ApiStatus.ConnectionError;
                result.Error = "Không kết nối được máy chủ. Kiểm tra GameApi đã chạy chưa.";
            }
            else if (request.result == UnityWebRequest.Result.ProtocolError ||
                     request.result == UnityWebRequest.Result.DataProcessingError)
            {
                result.Status = ApiStatus.ProtocolError;
                result.Error = ParseError(request.downloadHandler != null ? request.downloadHandler.text : null, request.responseCode);
            }
            else
            {
                result.Status = ApiStatus.Success;
                var text = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
                if (wrapArray)
                {
                    text = "{\"items\":" + text + "}";
                }

                try
                {
                    result.Data = JsonUtility.FromJson<T>(text);
                }
                catch (Exception)
                {
                    result.Status = ApiStatus.ProtocolError;
                    result.Error = "Dữ liệu máy chủ không đúng định dạng.";
                }
            }

            done?.Invoke(result);
        }
        finally
        {
            request.Dispose();
        }
    }

    private static string ParseError(string body, long statusCode)
    {
        if (!string.IsNullOrEmpty(body))
        {
            try
            {
                var error = JsonUtility.FromJson<ErrorDto>(body);
                if (error != null && !string.IsNullOrEmpty(error.message))
                {
                    return error.message;
                }
            }
            catch
            {
                // Bỏ qua, dùng thông báo mặc định bên dưới.
            }
        }

        return "Lỗi máy chủ (" + statusCode + ")";
    }
}
