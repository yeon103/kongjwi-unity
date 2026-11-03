using System.Collections;
using UnityEngine;

namespace Kongjwi
{
    public enum SessionState { Ready, Playing, Paused, Falling, Failed, Cleared }
    public sealed class GameSession : MonoBehaviour
    {
        public StageDefinition[] stages;
        public BalanceCharacter characterPrefab;
        public BalanceCharacter previewCharacter;
        public GameObject previewEnvironment;
        public CoopInput input;
        public GameSoundPlayer sound;
        public FollowCamera followCamera;
        [Min(0)] public int initialStage;
        public SessionState State { get; private set; } = SessionState.Ready;
        public BalanceCharacter Character { get; private set; }
        public StageDefinition CurrentStage => stages[StageIndex];
        public int StageIndex { get; private set; }
        public bool Swapped { get; private set; }
        public int Falls { get; private set; }
        public string Message { get; private set; }
        public string Toast { get; private set; }
        public float ToastUntil { get; private set; }
        GameObject environment;
        public int ResultStars => Character ? BalanceSettings.Stars(Character.water.Remaining) : 0;
        void Start()
        {
            if (stages == null || stages.Length == 0 || !characterPrefab) { Debug.LogError("Kongjwi: Missing stage or character reference."); enabled = false; return; }
            StageIndex = Mathf.Clamp(initialStage, 0, stages.Length - 1);
            // Keep authored scene previews as inactive templates, preserving scene edits on retry.
            if (previewCharacter) previewCharacter.gameObject.SetActive(false);
            if (previewEnvironment) previewEnvironment.SetActive(false);
            LoadStage(StageIndex, true);
        }
        public void LoadStage(int index, bool resetRoles)
        {
            StopAllCoroutines(); Time.timeScale = 1;
            if (Character) { Character.SetActive(false); Destroy(Character.gameObject); }
            if (environment) Destroy(environment);
            StageIndex = Mathf.Clamp(index, 0, stages.Length - 1);
            if (resetRoles) { Swapped = false; Falls = 0; }
            environment = Instantiate(StageIndex == 0 && previewEnvironment ? previewEnvironment : CurrentStage.environmentPrefab);
            environment.name = CurrentStage.displayName; environment.SetActive(true);
            if (StageIndex == 0 && previewCharacter) Character = Instantiate(previewCharacter, previewCharacter.transform.position, previewCharacter.transform.rotation);
            else Character = Instantiate(characterPrefab, CurrentStage.spawn, Quaternion.identity);
            Character.name = "Kongjwi (Runtime)";
            Character.Configure(this, input);
            Character.gameObject.SetActive(true);
            SuppliedArt.Apply(Character, environment);
            State = SessionState.Ready; Message = "호흡 맞출 준비됐어?"; Toast = "";
            if (Camera.main) Camera.main.backgroundColor = CurrentStage.sky;
            followCamera.ResetView();
        }
        public void Begin()
        {
            if (State != SessionState.Ready) return;
            State = SessionState.Playing; Character.SetActive(true); sound.Play(GameSound.Click);
        }
        public void Retry() { if (State == SessionState.Falling) return; LoadStage(StageIndex, false); }
        public void Pause() { if (State == SessionState.Playing) { State = SessionState.Paused; Time.timeScale = 0; } }
        public void TogglePause()
        {
            if (State == SessionState.Paused) { State = SessionState.Playing; Time.timeScale = 1; } else Pause();
        }
        public void Fall(string reason)
        {
            if (State != SessionState.Playing) return;
            State = SessionState.Falling; Message = reason; Falls++;
            Character.Ragdoll(); sound.Play(GameSound.Fall); StartCoroutine(FinishFall());
        }
        IEnumerator FinishFall()
        {
            yield return new WaitForSeconds(Character.settings.fallAnimationSeconds);
            if (CurrentStage.swapOnFall) Swapped = !Swapped;
            Character.body.simulated = false; State = SessionState.Failed;
        }
        public void Complete()
        {
            if (State != SessionState.Playing) return;
            State = SessionState.Cleared; Character.SetActive(false);
            ProgressStore.Save(CurrentStage, StageIndex, ResultStars, stages.Length); sound.Play(GameSound.Clear);
        }
        public void Next() { LoadStage((StageIndex + 1) % stages.Length, true); }
        public void Notify(string text) { Toast = text; ToastUntil = Time.unscaledTime + 2.5f; }
        void OnDestroy() { Time.timeScale = 1; }
    }
}
