namespace MarketWatch_Web.Services
{
    public class LanguageService
    {
        public bool IsFilipino { get; private set; }
        public event Action? OnChange;

        public void Toggle()
        {
            IsFilipino = !IsFilipino;
            OnChange?.Invoke();
        }

        public string T(string en, string fil) => IsFilipino ? fil : en;
    }
}