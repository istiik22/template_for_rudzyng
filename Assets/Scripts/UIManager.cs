using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    // ===== API НАСТРОЙКИ =====
    private const string API_KEY = "cat_1777181326_rTmMuVFhqcP8fHEnCxBs5p4DhvjEyUVr03lQ2g28pAE";
    private const string API_URL = "http://158.160.104.26:9001";
    // =========================

    [Header("UI Elements - Panels")]
    public GameObject loginPanel;
    public GameObject mainPanel;
    public GameObject pointsPanel;
    public GameObject errorPanel;
    public GameObject gamesPanel;

    [Header("UI Elements - Texts")]
    public Text pointsText;
    public Text errorText;
    public Text accountUserIdText;
    public Text gamesListText;

    [Header("UI Elements - InputFields")]
    public InputField emailInput;
    public InputField passwordInput;
    public InputField pointsInput;
    public InputField gameIdInput;
    public InputField targetUserIdInput;

    [Header("UI Elements - Buttons")]
    public Button loginButton;
    public Button getPointsButton;
    public Button addPointsButton;
    public Button logoutButton;
    public Button refreshGamesButton;
    public Button getPointsByIdButton;

    private string userId = null;
    private int userPoints = 0;

    void Start()
    {
        // Разрешаем HTTP запросы для всех платформ
#if UNITY_WEBGL && !UNITY_EDITOR
        UnityWebRequest.ClearCookieCache();
#else
        System.Net.ServicePointManager.ServerCertificateValidationCallback = (sender, certificate, chain, sslPolicyErrors) => true;
        System.Net.ServicePointManager.Expect100Continue = false;
        System.Net.ServicePointManager.DefaultConnectionLimit = 100;
        System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12 | System.Net.SecurityProtocolType.Tls11;
#endif

        Screen.SetResolution(430, 800, false);

        if (errorPanel != null) errorPanel.SetActive(false);
        if (loginPanel != null) loginPanel.SetActive(true);
        if (mainPanel != null) mainPanel.SetActive(true);
        if (pointsPanel != null) pointsPanel.SetActive(false);
        if (gamesPanel != null) gamesPanel.SetActive(false);

        if (loginButton != null) loginButton.onClick.AddListener(() => StartCoroutine(OnLoginClick()));
        if (getPointsButton != null) getPointsButton.onClick.AddListener(() => StartCoroutine(OnGetPointsClick()));
        if (addPointsButton != null) addPointsButton.onClick.AddListener(() => StartCoroutine(OnAddPointsClick()));
        if (logoutButton != null) logoutButton.onClick.AddListener(OnLogoutClick);
        if (refreshGamesButton != null) refreshGamesButton.onClick.AddListener(() => StartCoroutine(OnRefreshGamesClick()));
        if (getPointsByIdButton != null) getPointsByIdButton.onClick.AddListener(() => StartCoroutine(OnGetPointsByIdClick()));

        Debug.Log($"API URL: {API_URL}");
        Debug.Log($"API ключ: {(string.IsNullOrEmpty(API_KEY) ? "ОТСУТСТВУЕТ!" : "Установлен")}");
    }

    
    IEnumerator OnLoginClick()
    {
        string email = emailInput?.text ?? "";
        string password = passwordInput?.text ?? "";

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowError("Введите email и пароль");
            yield break;
        }

        if (string.IsNullOrEmpty(API_KEY))
        {
            ShowError("API ключ не установлен!");
            yield break;
        }

        ShowMessage("Выполняется вход...");

        
        LoginRequestData loginData = new LoginRequestData();
        loginData.email = email;      
        loginData.password = password; 

        string jsonBody = JsonUtility.ToJson(loginData);
        Debug.Log($"[LOGIN] Отправляю JSON: {jsonBody}"); 

        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        using (UnityWebRequest request = new UnityWebRequest($"{API_URL}/api/account/login", "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("X-API-Key", API_KEY);

            yield return request.SendWebRequest();

            Debug.Log($"[LOGIN] Response code: {request.responseCode}");
            Debug.Log($"[LOGIN] Response body: {request.downloadHandler?.text}");

            if (request.result == UnityWebRequest.Result.Success && request.responseCode == 200)
            {
                try
                {
                    LoginResponse response = JsonUtility.FromJson<LoginResponse>(request.downloadHandler.text);

                    if (response != null && !string.IsNullOrEmpty(response.userId))
                    {
                        OnLoginSuccess(response.userId);
                        ShowMessage("Вход выполнен успешно!");
                        StartCoroutine(OnGetPointsClick());
                        StartCoroutine(OnRefreshGamesClick());
                    }
                    else if (response != null && !string.IsNullOrEmpty(response.token))
                    {
                        OnLoginSuccess(response.token);
                        ShowMessage("Вход выполнен успешно!");
                        StartCoroutine(OnGetPointsClick());
                        StartCoroutine(OnRefreshGamesClick());
                    }
                    else
                    {
                        ShowError($"Неверный формат ответа: {request.downloadHandler.text}");
                    }
                }
                catch (System.Exception e)
                {
                    ShowError($"Ошибка парсинга: {e.Message}\nОтвет: {request.downloadHandler.text}");
                }
            }
            else
            {
                string errorBody = request.downloadHandler?.text ?? "Нет тела ошибки";
                ShowError($"Ошибка входа (код: {request.responseCode}): {errorBody}");
            }
        }
    }

    IEnumerator OnGetPointsClick()
    {
        if (string.IsNullOrEmpty(userId))
        {
            ShowError("Сначала авторизуйтесь");
            yield break;
        }

        using (UnityWebRequest request = new UnityWebRequest($"{API_URL}/api/users/{userId}/points", "GET"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("X-API-Key", API_KEY);

            yield return request.SendWebRequest();

            Debug.Log($"[POINTS] Code: {request.responseCode}, Body: {request.downloadHandler?.text}");

            if (request.result == UnityWebRequest.Result.Success && request.responseCode == 200)
            {
                try
                {
                    PointsResponse response = JsonUtility.FromJson<PointsResponse>(request.downloadHandler.text);
                    userPoints = response.points;
                    if (pointsText != null) pointsText.text = $"Баллы: {userPoints}";
                }
                catch (System.Exception e)
                {
                    ShowError($"Ошибка парсинга: {e.Message}");
                }
            }
            else
            {
                ShowError($"Ошибка получения баллов: {request.responseCode} - {request.downloadHandler?.text}");
            }
        }
    }

    IEnumerator OnGetPointsByIdClick()
    {
        string targetId = targetUserIdInput?.text ?? "";
        if (string.IsNullOrEmpty(targetId))
        {
            ShowError("Введите User ID");
            yield break;
        }

        using (UnityWebRequest request = new UnityWebRequest($"{API_URL}/api/users/{targetId}/points", "GET"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("X-API-Key", API_KEY);

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success && request.responseCode == 200)
            {
                try
                {
                    PointsResponse response = JsonUtility.FromJson<PointsResponse>(request.downloadHandler.text);
                    ShowMessage($"Баллы пользователя {targetId}: {response.points}");
                }
                catch (System.Exception e)
                {
                    ShowError($"Ошибка: {e.Message}");
                }
            }
            else
            {
                ShowError($"Ошибка: {request.responseCode} - {request.downloadHandler?.text}");
            }
        }
    }

    IEnumerator OnAddPointsClick()
    {
        if (string.IsNullOrEmpty(userId))
        {
            ShowError("Сначала авторизуйтесь");
            yield break;
        }

        if (!int.TryParse(pointsInput?.text, out int points) || points <= 0)
        {
            ShowError("Введите корректное количество баллов");
            yield break;
        }

        string gameId = gameIdInput?.text ?? "";
        if (string.IsNullOrEmpty(gameId))
        {
            ShowError("Введите Game ID");
            yield break;
        }

        string targetUserId = string.IsNullOrEmpty(targetUserIdInput?.text) ? userId : targetUserIdInput.text;

        AddPointsRequestData data = new AddPointsRequestData();
        data.amount = points;

        string jsonBody = JsonUtility.ToJson(data);
        Debug.Log($"[ADD POINTS] Sending: {jsonBody}");

        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        using (UnityWebRequest request = new UnityWebRequest($"{API_URL}/api/users/{targetUserId}/games/{gameId}/points", "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("X-API-Key", API_KEY);

            yield return request.SendWebRequest();

            Debug.Log($"[ADD POINTS] Code: {request.responseCode}, Body: {request.downloadHandler?.text}");

            if (request.result == UnityWebRequest.Result.Success && request.responseCode == 200)
            {
                ShowMessage("Баллы добавлены успешно!");
                StartCoroutine(OnGetPointsClick());
            }
            else
            {
                ShowError($"Ошибка добавления баллов: {request.responseCode} - {request.downloadHandler?.text}");
            }
        }
    }

    IEnumerator OnRefreshGamesClick()
    {
        using (UnityWebRequest request = new UnityWebRequest($"{API_URL}/api/games/my", "GET"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("X-API-Key", API_KEY);

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success && request.responseCode == 200)
            {
                string json = request.downloadHandler.text;
                var games = ParseGameList(json);
                UpdateGamesList(games);
            }
            else
            {
                ShowError($"Ошибка загрузки игр: {request.responseCode} - {request.downloadHandler?.text}");
            }
        }
    }

    List<GameInfo> ParseGameList(string json)
    {
        List<GameInfo> games = new List<GameInfo>();

        try
        {
            json = json.Trim();

            if (json.StartsWith("["))
            {
                GameArrayWrapper wrapper = new GameArrayWrapper();
                string wrappedJson = "{\"games\":" + json + "}";
                wrapper = JsonUtility.FromJson<GameArrayWrapper>(wrappedJson);
                if (wrapper?.games != null)
                    games = new List<GameInfo>(wrapper.games);
            }
            else
            {
                GamesWrapper wrapper = JsonUtility.FromJson<GamesWrapper>(json);
                if (wrapper?.items != null)
                    games = wrapper.items;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Parse error: {e.Message}\nJSON: {json}");
        }

        return games;
    }

    void UpdateGamesList(List<GameInfo> games)
    {
        if (gamesListText == null) return;

        if (games == null || games.Count == 0)
        {
            gamesListText.text = "Список игр пуст. Нажмите «Обновить список игр».";
            return;
        }

        StringBuilder displayText = new StringBuilder();
        foreach (var game in games)
        {
            displayText.AppendLine($"Game ID: {game.gameId}, Название: {game.gameTitle}");
        }
        gamesListText.text = displayText.ToString();
    }

    void OnLoginSuccess(string receivedUserId)
    {
        userId = receivedUserId;
        userPoints = 0;
        ShowMainScreen(true);

        if (emailInput != null) emailInput.text = "";
        if (passwordInput != null) passwordInput.text = "";
    }

    void OnLogoutClick()
    {
        userId = null;
        userPoints = 0;
        ShowMainScreen(false);

        if (pointsInput != null) pointsInput.text = "";
        if (gameIdInput != null) gameIdInput.text = "";
        if (targetUserIdInput != null) targetUserIdInput.text = "";

        ShowMessage("Вы вышли из системы");
    }

    void ShowMainScreen(bool isAuthorized)
    {
        if (mainPanel != null) mainPanel.SetActive(true);
        if (loginPanel != null) loginPanel.SetActive(!isAuthorized);
        if (pointsPanel != null) pointsPanel.SetActive(isAuthorized);
        if (gamesPanel != null) gamesPanel.SetActive(isAuthorized);

        if (isAuthorized)
        {
            if (pointsText != null) pointsText.text = $"Баллы: {userPoints}";
            if (accountUserIdText != null) accountUserIdText.text = $"User ID: {userId}";
        }
    }

    void ShowError(string message)
    {
        Debug.LogError($"Ошибка: {message}");
        if (errorPanel != null) errorPanel.SetActive(true);
        if (errorText != null) errorText.text = message;
        StartCoroutine(HideErrorAfterDelay(3f));
    }

    void ShowMessage(string message)
    {
        Debug.Log($"Сообщение: {message}");
        if (errorPanel != null) errorPanel.SetActive(true);
        if (errorText != null) errorText.text = message;
        StartCoroutine(HideErrorAfterDelay(2f));
    }

    IEnumerator HideErrorAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (errorPanel != null) errorPanel.SetActive(false);
    }

    // ========== КЛАССЫ ДЛЯ СЕРИАЛИЗАЦИИ ==========

    // класс для ОТПРАВКИ данных логина
    [System.Serializable]
    public class LoginRequestData
    {
        public string email;    
        public string password; 
    }

    [System.Serializable]
    public class LoginResponse
    {
        public string userId;
        public string token;    
    }

    [System.Serializable]
    public class PointsResponse
    {
        public int points;
    }

    [System.Serializable]
    public class AddPointsRequestData
    {
        public int amount;
    }

    [System.Serializable]
    public class GameInfo
    {
        public int gameId;
        public string gameTitle;
        public string gamePublicationDate;
    }

    [System.Serializable]
    public class GamesWrapper
    {
        public List<GameInfo> items;
    }

    [System.Serializable]
    public class GameArrayWrapper
    {
        public GameInfo[] games;
    }
}

// Класс для обхода проверки сертификатов
public class BypassCertificateHandler : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData)
    {
        return true;
    }
}