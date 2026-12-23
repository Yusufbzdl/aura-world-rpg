using AuraWorld.Core;
using AuraWorld.Player;
using AuraWorld.VFX;
using UnityEngine;

namespace AuraWorld.World
{
    /// <summary>
    /// [F] veya [E] etkileşimli NPC / Tilo Dükkânı / Yıkık Tapınak / Zanaat Tezgâhı.
    /// Yaklaşıldığında ekranda "[F] Nine Maro ile konuş" ipucu gösterir; asla sessiz Debug.Log bırakmaz!
    /// </summary>
    public class NpcInteractable : MonoBehaviour
    {
        [SerializeField] private string npcName = "Nine Maro";
        [SerializeField] private string roleLabel = "Konuş";
        [SerializeField] private int questChapterTrigger = 0;
        [SerializeField] private string dialogueLine = "Yumurtanın nabzı uyanıyor, Yemin Taşıyan!";
        [SerializeField] private string openModalKey = ""; // "Egg", "Market", "Crafting", "Quests", ""

        public static NpcInteractable NearestActive { get; private set; }
        public string DisplayName => npcName;
        public string PromptText => $"[F] {npcName} — {roleLabel}";

        private bool _playerInside;
        private PlayerController _boundPlayer;

        public void Configure(string pName, string line, int chapterTrigger = 0, string modalKey = "", string role = "Konuş")
        {
            npcName = pName;
            dialogueLine = line;
            questChapterTrigger = chapterTrigger;
            openModalKey = modalKey;
            roleLabel = role;
        }

        private void Start()
        {
            var sc = GetComponent<SphereCollider>();
            if (sc == null)
            {
                sc = gameObject.AddComponent<SphereCollider>();
                sc.radius = 3.8f;
                sc.center = new Vector3(0f, 1.2f, 0f);
            }
            sc.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            var pc = other.GetComponentInParent<PlayerController>();
            if (pc == null) return;
            _playerInside = true;
            _boundPlayer = pc;
            NearestActive = this;
            pc.InteractPressed += OnInteract;
        }

        private void OnTriggerExit(Collider other)
        {
            var pc = other.GetComponentInParent<PlayerController>();
            if (pc == null || pc != _boundPlayer) return;
            _playerInside = false;
            pc.InteractPressed -= OnInteract;
            _boundPlayer = null;
            if (NearestActive == this) NearestActive = null;
        }

        private void OnDestroy()
        {
            if (_boundPlayer != null) _boundPlayer.InteractPressed -= OnInteract;
            if (NearestActive == this) NearestActive = null;
        }

        private void OnInteract()
        {
            if (!_playerInside) return;
            GameState.Instance.RaiseDialogue(npcName, dialogueLine);
            if (questChapterTrigger > 0 && GameState.Instance.CompleteQuestChapter(questChapterTrigger))
            {
                SkillVFXService.Instance.SpawnShockwave(transform.position, 4.2f, AuraPalette.SunGold, 0.45f);
            }
            if (!string.IsNullOrEmpty(openModalKey))
            {
                GameState.Instance.RequestOpenModal(openModalKey);
            }
        }
    }
}
