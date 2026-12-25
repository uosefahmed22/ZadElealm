namespace ZadElealm.Core.Models.Identity
{
    public class AuthResult
    {
        public bool Result { get; set; }
        public string message { get; set; }
        public UserDTO UserData { get; set; }
    }
}
