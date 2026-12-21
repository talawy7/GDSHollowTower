// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// Week 2: Claude changed it to 2 element slots for the new GDD.
//
// GDD 4.5 / 5.1: the witch equips 2 skills, each one an element.
// Scroll the mouse wheel (without holding E) to switch between them.
// Two different elements = you can set up elemental reactions (GDD 5.4).
// The workbench (week 5) will call SetSlot() to change them.
// 14 Dec (Tala: "change element on 1 instead of Z, the skills stay on the scroll wheel"): pressing 1 raises
//   OnSlotPressedAgain for the current skill; the HUD script then changes that skill's element.
//   1 and 2 no longer pick a skill (the mouse wheel does).
// 21 Dec (Tala: "there are 2 elements down, make them 3"): 3 skill slots. An empty slot is filled at Start with
//   an element she doesn't have yet (so the player prefab's old 2-slot list gets Lightning as the third).

using System;
using System.Collections.Generic;
using HollowTower.Data;
using UnityEngine;

namespace HollowTower.Player
{
    [RequireComponent(typeof(PlayerInputReader))]
    public class SpellLoadout : MonoBehaviour
    {
        public const int SlotCount = 3; // 21 Dec: was 2

        [SerializeField] private ElementData[] slots = new ElementData[SlotCount];

        private PlayerInputReader input;
        private int current;

        public int CurrentIndex => current;
        public ElementData Current => slots[current];
        public IReadOnlyList<ElementData> Slots => slots;

        /// <summary>(new index) — fired when the selected skill changes.</summary>
        public event Action<int> OnSlotSelected;
        /// <summary>(slot index) — fired when a slot's element changes.</summary>
        public event Action<int> OnSlotChanged;
        public event Action<int> OnSlotPressedAgain;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            FixSlotArray();
        }

        private void OnValidate() => FixSlotArray();

        // 21 Dec: fill empty slots with elements not already equipped (Fire, Ice, Lightning order).
        private void Start()
        {
            var all = Resources.FindObjectsOfTypeAll<ElementData>();
            Array.Sort(all, (a, b) => a.type.CompareTo(b.type));
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i] != null) continue;
                foreach (var e in all)
                    if (e != null && Array.IndexOf(slots, e) < 0) { slots[i] = e; OnSlotChanged?.Invoke(i); break; }
            }
        }

        private void FixSlotArray()
        {
            if (slots == null || slots.Length != SlotCount) Array.Resize(ref slots, SlotCount);
        }

        private void Update()
        {
            int pressed = input.SlotPressed;
            // 1 = change the current skill's element (was Z). Skills are switched with the mouse wheel only.
            if (pressed == 0) OnSlotPressedAgain?.Invoke(current);

            // While E or Q is held the wheel picks the delivery style / Q skill instead.
            if (!input.DeliveryHeld && !input.ChainReactionHeld && input.Scroll != 0) Select((current + 1) % SlotCount);
        }

        public void Select(int index)
        {
            index = Mathf.Clamp(index, 0, SlotCount - 1);
            if (index == current || slots[index] == null) return;
            current = index;
            OnSlotSelected?.Invoke(current);
        }

        public void SetSlot(int index, ElementData element)
        {
            if (index < 0 || index >= SlotCount) return;
            slots[index] = element;
            OnSlotChanged?.Invoke(index);
        }
    }
}
