using System;
using System.Collections.Specialized;
using System.IO;
using System.Net;

namespace Pastebin
{
    class PastebinClient
    {
        private const string _apiPostUrl = "http://pastebin.com/api/api_post.php";
        private const string _apiLoginUrl = "http://pastebin.com/api/api_login.php";

        private readonly string _apiDevKey;
        private string _Username;
        private string _apiUserKey;

        public PastebinClient(string apiDevKey)
        {
            if (string.IsNullOrEmpty(apiDevKey))
                throw new ArgumentNullException("apiDevKey");
            _apiDevKey = apiDevKey;
        }

        public string Username
        {
            get { return _Username; }
        }

        public void Login(string Username, string Password)
        {
            if (string.IsNullOrEmpty(Username))
                throw new ArgumentNullException("Username");
            if (string.IsNullOrEmpty(Password))
                throw new ArgumentNullException("Password");

            var parameters = GetBaseParameters();
            parameters[ApiParameters.Username] = Username;
            parameters[ApiParameters.UserPassword] = Password;

            WebClient client = new WebClient();
            byte[] bytes = client.UploadValues(_apiLoginUrl, parameters);
            string resp = GetResponseText(bytes);
            if (resp.StartsWith("Bad API request"))
                throw new PastebinApiException(resp);

            _Username = Username;
            _apiUserKey = resp;
        }

        public void Logout()
        {
            _Username = null;
            _apiUserKey = null;
        }

        public string Paste(PastebinEntry entry)
        {
            if (entry == null)
                throw new ArgumentNullException("entry");
            if (string.IsNullOrEmpty(entry.Text))
                throw new ArgumentException("The paste text must be set", "entry");

            var parameters = GetBaseParameters();
            parameters[ApiParameters.Option] = "paste";
            parameters[ApiParameters.PasteCode] = entry.Text;
            SetIfNotEmpty(parameters, ApiParameters.PasteName, entry.Title);
            SetIfNotEmpty(parameters, ApiParameters.PasteFormat, entry.Format);
            SetIfNotEmpty(parameters, ApiParameters.PastePrivate, entry.Private ? "1" : "0");
            SetIfNotEmpty(parameters, ApiParameters.PasteExpireDate, FormatExpireDate(entry.Expiration));
            SetIfNotEmpty(parameters, ApiParameters.UserKey, _apiUserKey);

            WebClient client = new WebClient();
            byte[] bytes = client.UploadValues(_apiPostUrl, parameters);
            string resp = GetResponseText(bytes);
            if (resp.StartsWith("Bad API request"))
                throw new PastebinApiException(resp);
            return resp;

        }

        private static string FormatExpireDate(PastebinExpiration expiration)
        {
            switch (expiration)
            {
                case PastebinExpiration.Never:
                    return "N";
                case PastebinExpiration.TenMinutes:
                    return "10M";
                case PastebinExpiration.OneHour:
                    return "1H";
                case PastebinExpiration.OneDay:
                    return "1D";
                case PastebinExpiration.OneMonth:
                    return "1M";
                default:
                    throw new ArgumentException("Invalid expiration date");
            }
        }

        private static void SetIfNotEmpty(NameValueCollection parameters, string name, string value)
        {
            if (!string.IsNullOrEmpty(value))
                parameters[name] = value;
        }

        private NameValueCollection GetBaseParameters()
        {
            var parameters = new NameValueCollection();
            parameters[ApiParameters.DevKey] = _apiDevKey;

            return parameters;
        }

        private static string GetResponseText(byte[] bytes)
        {
            using (var ms = new MemoryStream(bytes))
            using (var reader = new StreamReader(ms))
            {
                return reader.ReadToEnd();
            }
        }

        private static class ApiParameters
        {
            public const string DevKey = "api_dev_key";
            public const string UserKey = "api_user_key";
            public const string Option = "api_option";
            public const string Username = "api_user_name";
            public const string UserPassword = "api_user_password";
            public const string PasteCode = "api_paste_code";
            public const string PasteName = "api_paste_name";
            public const string PastePrivate = "api_paste_private";
            public const string PasteFormat = "api_paste_format";
            public const string PasteExpireDate = "api_paste_expire_date";
        }
    }

    public class PastebinApiException : Exception
    {
        public PastebinApiException(string message)
            : base(message)
        {
        }
    }

    public class PastebinEntry
    {
        public string Title { get; set; }
        public string Text { get; set; }
        public string Format { get; set; }
        public bool Private { get; set; }
        public PastebinExpiration Expiration { get; set; }
    }

    public enum PastebinExpiration
    {
        Never,
        TenMinutes,
        OneHour,
        OneDay,
        OneMonth
    }
}