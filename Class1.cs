using HarmonyLib;
using KaedePassive;
using LOR_BattleUnit_UI;
using LOR_DiceSystem;
using LOR_XML;
using Mod;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using Random = System.Random;

namespace KaedePassive
{
    public static class ModUtil // 諸々はここに
    {
        public static string packageId = "KaedeCorePage"; // パッケージId
    }


    public static class BufUtil // バフに関する処理を追加する
    {
        /// <summary>
        /// 指定スタック数のバフを付与する。既に付与されていれば加算する。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="self"></param>
        /// <param name="stack"></param>
        public static void AddBufOrAddStack<T>(this BattleUnitBufListDetail self, int stack) where T : BattleUnitBuf, new()
        {
            T buf = self.GetBuf<T>();

            if (buf == null)
            {
                T customBuf = new T();
                customBuf.stack = stack;
                self.AddBuf(customBuf);
                customBuf.OnAddBuf(stack);
            }
            else
            {
                buf.stack += stack;
                buf.OnAddBuf(stack);
            }
        }

        /// <summary>
        /// 指定スタック数のバフを次の幕に付与する。既に付与されていれば加算する。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="self"></param>
        /// <param name="stack"></param>
        public static void AddReadyBufOrAddStack<T>(this BattleUnitBufListDetail self, int stack) where T : BattleUnitBuf, new()
        {
            T buf = self.GetReadyBuf<T>();

            if (buf == null)
            {
                T customBuf = new T();
                customBuf.stack = stack;
                self.AddReadyBuf(customBuf);
                customBuf.OnAddBuf(stack);
            }
            else
            {
                buf.stack += stack;
                buf.OnAddBuf(stack);
            }
        }

        /// <summary>
        /// バフのスタック数を取得する。取得できない場合は既定値を返す
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="self"></param>
        /// <param name="orElse"></param>
        /// <returns></returns>
        public static int GetStackOrElse<T>(this BattleUnitBufListDetail self, int orElse = 0) where T : BattleUnitBuf
        {
            T battleUnitBuf = self.GetBuf<T>();

            return battleUnitBuf?.stack ?? orElse;
        }

        /// <summary>
        /// 次の幕のバフのスタック数を取得する。取得できない場合は既定値を返す
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="self"></param>
        /// <param name="orElse"></param>
        /// <returns></returns>
        public static int GetReadyStackOrElse<T>(this BattleUnitBufListDetail self, int orElse = 0) where T : BattleUnitBuf
        {
            T battleUnitBuf = self.GetReadyBuf<T>();

            return battleUnitBuf?.stack ?? orElse;
        }

        /// <summary>
        /// バフを取得する
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="self"></param>
        /// <returns></returns>
        public static T GetBuf<T>(this BattleUnitBufListDetail self) where T : BattleUnitBuf
        {
            T battleUnitBuf = self.GetActivatedBufList().Find(x => x is T && !x.IsDestroyed()) as T;

            return battleUnitBuf;
        }

        /// <summary>
        /// 次の幕のバフを取得する
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="self"></param>
        /// <returns></returns>
        public static T GetReadyBuf<T>(this BattleUnitBufListDetail self) where T : BattleUnitBuf
        {
            T battleUnitBuf = self.GetReadyBufList().Find(x => x is T && !x.IsDestroyed()) as T;

            return battleUnitBuf;
        }
    }


    internal class PatchClass // パッチをまとめて置くためのフォルダ
    {
        // 下のパッチは専用ページパッチの1例。ざっくり言うと「このModのコアぺに専用ページが設定されているなら、このModの同番号のページも使えるようにする」パッチ
        [HarmonyPatch(typeof(BookModel), "SetXmlInfo")]
        public class BookModel_SetXmlInfo
        {
            public static void Postfix(BookModel __instance, BookXmlInfo ____classInfo, ref List<DiceCardXmlInfo> ____onlyCards)
            {
                bool flag = __instance.BookId.packageId == ModUtil.packageId;
                if (flag) // このModのコアぺなら
                {
                    foreach (int id in ____classInfo.EquipEffect.OnlyCard)// 全ての専用ページに対して
                    {
                        ____onlyCards.Add(ItemXmlDataList.instance.GetCardItem(new LorId(ModUtil.packageId, id), false));
                        // このModのその番号のページを専用ページとして追加する。
                    }
                }
            }
        }

        //充電を専用のものへ置き換える処理
        [HarmonyPatch(typeof(BattleUnitBuf_warpCharge), "get_keywordId")]
        public class BattleUnitBuf_warpCharge_get_keywordId
        {
            public static void Postfix(BattleUnitModel ____owner, ref string __result)
            {
                if (____owner != null && ____owner.passiveDetail.HasPassive<PassiveAbility_Expansion30WarpCharge>())
                {
                    __result = "WarpChargeKaede";
                }
            }
        }

        //所持可能充電最大値を変更する処理
        [HarmonyPatch(typeof(BattleUnitBuf_warpCharge), "OnAddBuf")]
        public class BattleUnitBuf_warpCharge_OnAddBuf
        {
            public static bool Prefix(BattleUnitBuf_warpCharge __instance, BattleUnitModel ____owner)
            {
                if (____owner != null && ____owner.passiveDetail.HasPassive<PassiveAbility_Expansion30WarpCharge>())
                {
                    // 上限を30に変更
                    if (__instance.stack > 30)
                    {
                        __instance.stack = 30;
                    }

                    if (____owner.IsImmune(__instance.bufType))
                    {
                        __instance.stack = 0;
                    }

                    return false;
                }
                return true;
            }
        }
    }


    public class KaedeInitializer : ModInitializer //この関数名を書き換えるときは必ず全部Ctrl + Hで置き換えること
    {
        public override void OnInitializeMod() //Modを読み込むときにしたいことをここに。大体のパッチはここで何かしないと動かないぞ！
        {
            Harmony harmony = new Harmony(ModUtil.packageId);
            // パッチ読み込みの一番初めにする定義
            //ModUtil.packageIdでなくても被らないstringならなんでも可。(毎回手作業で変えるの面倒だからModUtil.packageIdでいいけど)
            foreach (Type type in typeof(PatchClass).GetNestedTypes(AccessTools.all))
            {
                Debug.Log(ModUtil.packageId + " HarmonyPatch：" + type.Name);
                harmony.CreateClassProcessor(type).Patch();
            }

            // PatchClassにあるパッチを全部読みこんでデバッグ用のlogを出してる
            // このModの「同じアセンブリあるよ」っていうエラーを全部消す
            Singleton<ModContentManager>.Instance.GetErrorLogs().RemoveAll((string errorLog) => errorLog.Contains(ModUtil.packageId) && errorLog.Contains("The same assembly name already exists"));

        }
    }


    /// <summary>
    /// サイコロで最大値を出したらHP10%回復し充電10を得る、最低値を出したらHP10%減少し煙1を得る
    /// </summary>
    public class PassiveAbility_HealOrDamageOnRoll : PassiveAbilityBase
    {
        public override void OnRollDice(BattleDiceBehavior behavior)
        {
            //最大HPの10%
            int healOrDamage = (int)(owner.MaxHp * 0.1f);

            // 最大値の場合 → 回復
            if (behavior.DiceVanillaValue >= behavior.GetDiceMax())
            {
                owner.RecoverHP(healOrDamage);
                owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.WarpCharge, 10, owner);
            }

            // 最低値の場合 → ダメージ
            else if (behavior.DiceVanillaValue <= behavior.GetDiceMin())
            {
                owner.TakeDamage(healOrDamage, DamageType.Passive, null);
                owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Smoke, 1, owner);
            }
        }
    }


    /// <summary>
    /// 各幕開始時、体力の20%を失う
    /// </summary>
    public class PassiveAbility_PerformanceCost : PassiveAbilityBase
    {
        public override void OnRoundStart()
        {
            if (owner == null) return;

            // 最大HPの20%を計算
            int damage = (int)(owner.MaxHp * 0.2f);

            // 自分にダメージ
            owner.TakeDamage(damage, DamageType.Passive, owner, KeywordBuf.None);
        }
    }


    /// <summary>
    /// 煙の所持カウントを維持する
    /// </summary>
    public class PassiveAbility_MaintainSmoke : PassiveAbilityBase
    {
        public override void OnWaveStart()
        {
            _maintainSmoke = 0;
        }
        public override void OnRoundStart()
        {
            if (owner.bufListDetail.GetKewordBufStack(KeywordBuf.Smoke) > _maintainSmoke)
            {
                _maintainSmoke = owner.bufListDetail.GetKewordBufStack(KeywordBuf.Smoke);
            }
        }
        public override void OnRoundEnd()
        {
            if (owner.bufListDetail.GetKewordBufStack(KeywordBuf.Smoke) > _maintainSmoke)
            {
                _maintainSmoke = owner.bufListDetail.GetKewordBufStack(KeywordBuf.Smoke);
            }
        }
        public override void OnRoundEndTheLast()
        {
            BattleUnitBuf activatedBuf = this.owner.bufListDetail.GetActivatedBuf(KeywordBuf.Smoke);
            if (activatedBuf == null)
            {
                this.owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Smoke, this._maintainSmoke, this.owner);
            }
            else
            {
                if (activatedBuf.stack < this._maintainSmoke)
                {
                    activatedBuf.stack = this._maintainSmoke;
                }
            }
        }
        private int _maintainSmoke = 0;
    }


    /// <summary>
    /// 充電の最大値を30に
    /// </summary>
    public class PassiveAbility_Expansion30WarpCharge : PassiveAbilityBase
    {

    }


    /// <summary>
    /// ダイス最大値/最小値を出したとき、ランダムに強化/弱化効果を得る
    /// （パワー+1 / クイック+1 / 忍耐+1 / 光1回復 / 保護+1）
    /// （束縛+1 / マヒ+1 / 虚弱+1 / 武装解除+1 / 脆弱+1）
    /// </summary>
    public class PassiveAbility_RandomBuffOnMaxRoll : PassiveAbilityBase
    {
        private Random rng = new Random();

        public override void OnRollDice(BattleDiceBehavior behavior)
        {
            if (behavior.DiceVanillaValue >= behavior.GetDiceMax())
            {
                int choice = rng.Next(0, 5); // 0〜4の乱数
                switch (choice)
                {
                    case 0://パワー+1
                        owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Strength, 1, owner);
                        break;
                    case 1://クイック+1
                        owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Quickness, 1, owner);
                        break;
                    case 2://忍耐+1
                        owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Endurance, 1, owner);
                        break;
                    case 3://光+1
                        owner.cardSlotDetail.RecoverPlayPoint(1);
                        break;
                    case 4://保護+1
                        owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Protection, 1, owner);
                        break;
                }
            }

            if (behavior.DiceVanillaValue <= behavior.GetDiceMin())
            {
                int choice = rng.Next(0, 5); // 0〜4の乱数
                switch (choice)
                {
                    case 0://束縛+1
                        owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Binding, 1, owner);
                        break;
                    case 1://マヒ+1
                        owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Paralysis, 1, owner);
                        break;
                    case 2://虚弱+1
                        owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Weak, 1, owner);
                        break;
                    case 3://武装解除+1
                        owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Disarm, 1, owner);
                        break;
                    case 4://脆弱+1
                        owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Vulnerable, 1, owner);
                        break;
                }
            }
        }
    }


    /// <summary>
    /// 攻撃ダイスで最大値を出したとき、その攻撃のダメージをランダムで1~6倍にする
    /// </summary>
    public class PassiveAbility_RandomDamageOnMaxAttackRoll : PassiveAbilityBase
    {
        private Random rng = new Random();

        public override void BeforeGiveDamage(BattleDiceBehavior behavior)
        {
            // 攻撃ダイスのみ対象
            if (behavior.Type != BehaviourType.Atk)
                return;

            // 出目が最大値の場合のみ処理
            if (behavior.DiceVanillaValue >= behavior.GetDiceMax())
            {
                int multiplier = rng.Next(1, 7); // 1～6

                // dmgRateは%増加：+100 = 2倍
                behavior.ApplyDiceStatBonus(new DiceStatBonus
                {
                    dmgRate = 100 * (multiplier - 1)
                });
            }
        }
    }


    /// <summary>
    /// ダイス最小値を出したとき、充電を10消費して振り直す
    /// </summary>
    public class PassiveAbility_RerollWithWarpChage : PassiveAbilityBase
    {
        public override void ChangeDiceResult(BattleDiceBehavior behavior, ref int diceResult)
        {
            int diceMin = behavior.GetDiceMin();
            int diceMax = behavior.GetDiceMax();

            // 最低値を引いた場合
            if (diceResult <= diceMin)
            {
                BattleUnitBuf warpChageBuf = owner.bufListDetail.GetActivatedBuf(KeywordBuf.WarpCharge);

                if (warpChageBuf != null && warpChageBuf.stack >= 10)
                {
                    // 充電を10消費
                    warpChageBuf.stack -= 10;

                    // 出目を再計算（最小～最大で新しい値を作る）
                    diceResult = DiceStatCalculator.MakeDiceResult(diceMin, diceMax, 0);

                    // ログに反映
                    if (behavior.owner?.battleCardResultLog != null)
                    {
                        behavior.owner.battleCardResultLog.SetVanillaDiceValue(diceMin); // 元の出目は最低値だったことを記録
                        behavior.owner.battleCardResultLog.SetPassiveAbility(this);      // このパッシブによる再ロールであることを記録
                    }
                }
            }
        }
    }


    /// <summary>
    /// 通常時は 1スロット追加、充電30以上で 2スロット追加、さらに HP半分以下なら 3スロット追加し、幕開始時に1枚追加で引く
    /// </summary>
    public class PassiveAbility_KaedeSpeed : PassiveAbilityBase
    {
        public override int SpeedDiceNumAdder()
        {
            int bonus = 1; // 常時 +1

            // 充電が30以上なら +1
            if (owner?.bufListDetail.GetActivatedBufList().Exists(
                x => x.bufType == KeywordBuf.WarpCharge && x.stack >= 30) == true)
            {
                bonus++;
            }

            // 体力が半分以下なら +1
            if (owner != null && owner.hp <= owner.MaxHp / 2)
            {
                bonus++;
            }

            return bonus;
        }

        public override void OnRoundStart()
        {
            this.owner.allyCardDetail.DrawCards(1);
        }
    }
}