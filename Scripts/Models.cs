using System;

// Tên field trùng đúng camelCase JSON của GameApi để JsonUtility đọc được.
[Serializable]
public class LoginRequest
{
    public string username;
    public string password;
}

[Serializable]
public class LoginResponse
{
    public string token;
    public string username;
    public string role;
}

[Serializable]
public class AccountDto
{
    public int id;
    public string username;
    public string accountCode;
    public int balance;
    public int roleId;
    public string roleName;
}

[Serializable]
public class ClassDto
{
    public int id;
    public string name;
    public int baseHp;
    public int baseAttack;
    public int baseDefense;
    public int hpPerLevel;
    public int attackPerLevel;
    public int defensePerLevel;
}

[Serializable]
public class CharacterDto
{
    public int id;
    public string name;
    public int classId;
    public string className;
    public int level;
    public int hp;
    public int attack;
    public int defense;
    public int accountId;
}

[Serializable]
public class CreateCharacterRequest
{
    public string name;
    public int classId;
}

[Serializable]
public class ErrorDto
{
    public string message;
}

// JsonUtility không đọc được mảng ở root, nên bọc mảng của BE vào object.
[Serializable]
public class ClassList
{
    public ClassDto[] items;
}

[Serializable]
public class CharacterList
{
    public CharacterDto[] items;
}
