using System;

namespace Hidden.Core
{
    // A pretend ad that is over at once; the answer is asked each time, so a menu can change it while the game runs.
    public sealed class EditorAdService : IAdService
    {
        readonly Func<AdAnswer> answer;

        public bool Offers => true;

        public bool PrivacyRequired => false;

        public event Action ReadinessChanged;

        public EditorAdService(Func<AdAnswer> answer = null) => this.answer = answer ?? (() => AdAnswer.Finishes);

        public void Init()
        {
        }

        public void ShowPrivacy()
        {
        }

        public void Tick(float seconds, bool quiet)
        {
        }

        public bool IsReady(AdSpot spot) => answer() != AdAnswer.NoneLoaded;

        public void Show(AdSpot spot, Action onRewarded, Action onClosed)
        {
            if (answer() == AdAnswer.Finishes) onRewarded();
            onClosed();
        }

        public void AnswerChanged() => ReadinessChanged?.Invoke();
    }
}
