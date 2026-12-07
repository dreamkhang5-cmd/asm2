using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Toàn bộ UI của scene Main. Không gọi UnityWebRequest trực tiếp — chỉ dùng ApiClient.
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("Panels")]
    public GameObject PanelLogin;
    public GameObject PanelGame;

    [Header("PanelLogin")]
    public TMP_InputField InputUsername;
    public TMP_InputField InputPassword;
    public Button ButtonLogin;
    public TMP_Text TextLoginStatus;

    [Header("PanelGame")]
    public TMP_Text TextWelcome;
    public TMP_InputField InputCharacterName;
    public TMP_Dropdown DropdownClass;
    public Button ButtonCreate;
    public TMP_Dropdown DropdownCharacters;
    public TMP_Text TextStats;
    public Button ButtonLevelUp;
    public TMP_Text TextGameStatus;
    public Button ButtonLogout;

    private readonly ApiClient api = new ApiClient();
    private readonly List<ClassDto> classes = new List<ClassDto>();
    private readonly List<CharacterDto> characters = new List<CharacterDto>();
    private AccountDto account;
    private string token;
    private bool busy;
    private bool suppressDropdown;

    private static readonly Color OkColor = new Color(0.37f, 0.82f, 0.54f);
    private static readonly Color ErrorColor = new Color(1f, 0.42f, 0.37f);
    private static readonly Color MutedColor = new Color(0.6f, 0.64f, 0.62f);

    private void Start()
    {
        if (ButtonLogin == null || PanelLogin == null || PanelGame == null ||
            ButtonCreate == null || ButtonLevelUp == null || ButtonLogout == null ||
            DropdownClass == null || DropdownCharacters == null ||
            InputUsername == null || InputPassword == null || InputCharacterName == null ||
            TextLoginStatus == null || TextWelcome == null || TextStats == null || TextGameStatus == null)
        {
            Debug.LogError("GameUI chưa được gán đủ tham chiếu. Chạy menu GAM106/Build Main Scene.");
            return;
        }

        ButtonLogin.onClick.AddListener(OnLogin);
        ButtonCreate.onClick.AddListener(OnCreateCharacter);
        ButtonLevelUp.onClick.AddListener(OnLevelUp);
        ButtonLogout.onClick.AddListener(OnLogout);
        DropdownCharacters.onValueChanged.AddListener(OnCharacterSelected);

        InputPassword.contentType = TMP_InputField.ContentType.Password;
        InputCharacterName.characterLimit = 50;

        ShowLogin();

        // Chọn sẵn ô tên đăng nhập để gõ được ngay khi Game view có focus.
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(InputUsername.gameObject);
        }
        InputUsername.ActivateInputField();
    }

    // ---------------- Đăng nhập / đăng xuất ----------------

    private void OnLogin()
    {
        if (busy) return;

        var username = InputUsername.text.Trim();
        var password = InputPassword.text;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            SetLoginStatus("Vui lòng nhập đủ tên đăng nhập và mật khẩu.", true);
            return;
        }

        StartCoroutine(LoginRoutine(username, password));
    }

    private IEnumerator LoginRoutine(string username, string password)
    {
        busy = true;
        ButtonLogin.interactable = false;
        SetLoginStatus("Đang đăng nhập...", false);

        ApiResult<LoginResponse> login = null;
        yield return api.Login(username, password, result => login = result);

        if (login == null)
        {
            SetLoginStatus("Không có phản hồi từ máy chủ.", true);
            FinishLoginAttempt();
            yield break;
        }

        if (login.Status == ApiStatus.ConnectionError)
        {
            SetLoginStatus(login.Error, true);
            FinishLoginAttempt();
            yield break;
        }

        if (!login.IsSuccess || login.Data == null)
        {
            SetLoginStatus("Sai tên đăng nhập hoặc mật khẩu.", true);
            FinishLoginAttempt();
            yield break;
        }

        if (login.Data.role != "Player")
        {
            SetLoginStatus("Chỉ tài khoản Player được dùng giao diện game.", true);
            FinishLoginAttempt();
            yield break;
        }

        token = login.Data.token;

        ApiResult<AccountDto> me = null;
        yield return api.GetMe(token, result => me = result);

        if (me == null || me.Status == ApiStatus.ConnectionError)
        {
            SetLoginStatus(me != null ? me.Error : "Không tải được thông tin tài khoản.", true);
            token = null;
            FinishLoginAttempt();
            yield break;
        }

        if (!me.IsSuccess || me.Data == null)
        {
            SetLoginStatus(me.Error ?? "Phiên đăng nhập không hợp lệ.", true);
            token = null;
            FinishLoginAttempt();
            yield break;
        }

        account = me.Data;

        ApiResult<ClassList> classResult = null;
        yield return api.GetClasses(result => classResult = result);

        classes.Clear();
        if (classResult != null && classResult.IsSuccess && classResult.Data != null && classResult.Data.items != null)
        {
            classes.AddRange(classResult.Data.items);
        }

        yield return LoadCharactersRoutine();

        if (token == null)
        {
            FinishLoginAttempt();
            yield break;
        }

        RefreshClassDropdown();
        RefreshCharacterDropdown();

        TextWelcome.text = "Xin chào, " + account.username + " · Số dư: " + account.balance + " Xu";
        PanelLogin.SetActive(false);
        PanelGame.SetActive(true);
        SetLoginStatus(string.Empty, false);
        SetGameStatus("Chọn lớp, đặt tên rồi bấm Tạo nhân vật.", false);
        FinishLoginAttempt();
    }

    private void FinishLoginAttempt()
    {
        busy = false;
        if (ButtonLogin != null) ButtonLogin.interactable = true;
    }

    private void OnLogout()
    {
        token = null;
        account = null;
        classes.Clear();
        characters.Clear();

        InputUsername.text = string.Empty;
        InputPassword.text = string.Empty;
        InputCharacterName.text = string.Empty;

        DropdownClass.ClearOptions();
        DropdownCharacters.ClearOptions();
        TextWelcome.text = string.Empty;
        TextStats.text = string.Empty;
        TextGameStatus.text = string.Empty;
        TextLoginStatus.text = string.Empty;

        ShowLogin();
    }

    private void ShowLogin()
    {
        PanelLogin.SetActive(true);
        PanelGame.SetActive(false);
    }

    private void SessionExpired()
    {
        token = null;
        account = null;
        classes.Clear();
        characters.Clear();
        busy = false;
        if (ButtonLogin != null) ButtonLogin.interactable = true;
        PanelGame.SetActive(false);
        PanelLogin.SetActive(true);
        SetLoginStatus("Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại.", true);
    }

    // ---------------- Nhân vật ----------------

    private IEnumerator LoadCharactersRoutine()
    {
        ApiResult<CharacterList> result = null;
        yield return api.GetCharacters(token, value => result = value);

        if (result != null && result.ResponseCode == 401)
        {
            SessionExpired();
            yield break;
        }

        if (result == null || !result.IsSuccess || result.Data == null)
        {
            SetGameStatus(result != null ? result.Error : "Không tải được danh sách nhân vật.", true);
            yield break;
        }

        characters.Clear();
        if (result.Data.items != null)
        {
            characters.AddRange(result.Data.items);
        }
    }

    private void RefreshClassDropdown()
    {
        suppressDropdown = true;
        DropdownClass.ClearOptions();

        if (classes.Count == 0)
        {
            DropdownClass.options.Add(new TMP_Dropdown.OptionData("(Không có lớp)"));
        }
        else
        {
            foreach (var item in classes)
            {
                DropdownClass.options.Add(new TMP_Dropdown.OptionData(item.name));
            }
        }

        DropdownClass.value = 0;
        DropdownClass.RefreshShownValue();
        suppressDropdown = false;
    }

    private void RefreshCharacterDropdown()
    {
        suppressDropdown = true;
        DropdownCharacters.ClearOptions();

        if (characters.Count == 0)
        {
            DropdownCharacters.options.Add(new TMP_Dropdown.OptionData("(Chưa có nhân vật)"));
        }
        else
        {
            foreach (var item in characters)
            {
                DropdownCharacters.options.Add(new TMP_Dropdown.OptionData(item.name + " (Cấp " + item.level + ")"));
            }
        }

        DropdownCharacters.value = 0;
        DropdownCharacters.RefreshShownValue();
        suppressDropdown = false;
        UpdateStats();
    }

    private void OnCharacterSelected(int index)
    {
        if (suppressDropdown) return;
        UpdateStats();
    }

    private void UpdateStats()
    {
        if (characters.Count == 0 || DropdownCharacters.value < 0 || DropdownCharacters.value >= characters.Count)
        {
            TextStats.text = "Chưa có nhân vật.";
            ButtonLevelUp.interactable = false;
            return;
        }

        var character = characters[DropdownCharacters.value];
        TextStats.text =
            "Cấp: " + character.level + "\n" +
            "HP: " + character.hp + "\n" +
            "Attack: " + character.attack + "\n" +
            "Defense: " + character.defense;
        ButtonLevelUp.interactable = !busy && character.level < 100;

        if (character.level >= 100)
        {
            SetGameStatus("Nhân vật đã đạt cấp tối đa (100).", false);
        }
    }

    private void OnCreateCharacter()
    {
        if (busy || token == null) return;

        var name = InputCharacterName.text.Trim();
        if (name.Length < 2 || name.Length > 50)
        {
            SetGameStatus("Tên nhân vật phải từ 2 đến 50 ký tự.", true);
            return;
        }

        if (classes.Count == 0)
        {
            SetGameStatus("Chưa tải được danh sách lớp.", true);
            return;
        }

        var classId = classes[DropdownClass.value].id;
        StartCoroutine(CreateCharacterRoutine(name, classId));
    }

    private IEnumerator CreateCharacterRoutine(string name, int classId)
    {
        busy = true;
        ButtonCreate.interactable = false;
        SetGameStatus("Đang tạo nhân vật...", false);

        ApiResult<CharacterDto> result = null;
        yield return api.CreateCharacter(token, name, classId, value => result = value);

        busy = false;
        ButtonCreate.interactable = true;

        if (result != null && result.ResponseCode == 401)
        {
            SessionExpired();
            yield break;
        }

        if (result == null || !result.IsSuccess || result.Data == null)
        {
            SetGameStatus(result != null ? result.Error : "Tạo nhân vật thất bại.", true);
            yield break;
        }

        InputCharacterName.text = string.Empty;
        SetGameStatus("Đã tạo nhân vật " + result.Data.name + ".", false);

        yield return LoadCharactersRoutine();
        RefreshCharacterDropdown();
        SelectCharacterById(result.Data.id);
    }

    private void OnLevelUp()
    {
        if (busy || token == null || characters.Count == 0) return;

        var index = DropdownCharacters.value;
        if (index < 0 || index >= characters.Count) return;

        StartCoroutine(LevelUpRoutine(characters[index].id));
    }

    private IEnumerator LevelUpRoutine(int characterId)
    {
        busy = true;
        ButtonLevelUp.interactable = false;
        SetGameStatus("Đang thăng cấp...", false);

        ApiResult<CharacterDto> result = null;
        yield return api.LevelUp(token, characterId, value => result = value);

        busy = false;

        if (result != null && result.ResponseCode == 401)
        {
            SessionExpired();
            yield break;
        }

        if (result != null && result.ResponseCode == 409)
        {
            SetGameStatus("Nhân vật đã đạt cấp tối đa (100).", false);
            ButtonLevelUp.interactable = false;
            yield break;
        }

        if (result != null && result.ResponseCode == 404)
        {
            SetGameStatus("Không tìm thấy nhân vật. Đang tải lại danh sách...", true);
            yield return LoadCharactersRoutine();
            yield break;
        }

        if (result == null || !result.IsSuccess || result.Data == null)
        {
            SetGameStatus(result != null ? result.Error : "Thăng cấp thất bại.", true);
            ButtonLevelUp.interactable = true;
            yield break;
        }

        for (var i = 0; i < characters.Count; i++)
        {
            if (characters[i].id == characterId)
            {
                characters[i] = result.Data;
                break;
            }
        }

        RefreshCharacterDropdown();
        SelectCharacterById(characterId);
        SetGameStatus("Đã thăng cấp! Cấp " + result.Data.level + ".", false);
    }

    private void SelectCharacterById(int characterId)
    {
        var index = characters.FindIndex(item => item.id == characterId);
        if (index < 0) return;

        DropdownCharacters.value = index;
        DropdownCharacters.RefreshShownValue();
        UpdateStats();
    }

    // ---------------- Trạng thái ----------------

    private void SetLoginStatus(string message, bool isError)
    {
        TextLoginStatus.text = message;
        TextLoginStatus.color = isError ? ErrorColor : MutedColor;
    }

    private void SetGameStatus(string message, bool isError)
    {
        TextGameStatus.text = message;
        TextGameStatus.color = isError ? ErrorColor : OkColor;
    }
}
