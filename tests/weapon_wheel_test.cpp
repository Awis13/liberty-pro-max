// The weapon wheel's rules (src/weapon_wheel_logic.h): the held button, the
// part pointed at, WeaponInfo.xml and the rounds.

#include "weapon_wheel_logic.h"

#include <cstdio>

using namespace weapon_wheel;

namespace {

int g_failures = 0;
#define EXPECT(x) \
  do { \
    if (!(x)) { \
      std::fprintf(stderr, "weapon_wheel_test.cpp:%d: FAILED: %s\n", __LINE__, #x); \
      g_failures++; \
    } \
  } while (0)

void TestShortPress() {
  HoldButton b;
  EXPECT(!b.Update(false, true, 1000));
  EXPECT(!b.Update(true, true, 1010));  // not known yet
  EXPECT(!b.Update(true, true, 1100));
  EXPECT(!b.open());
  EXPECT(!b.tapped(1100));
  EXPECT(b.Update(false, true, 1110));  // it was a press: the game gets it
  EXPECT(b.tapped(1110) && !b.tapped(1150));
  EXPECT(b.Update(false, true, 1150));
  EXPECT(!b.Update(false, true, 1110 + HoldButton::kPulseMs));
  EXPECT(!b.Update(false, true, 9000));
}

void TestHold() {
  HoldButton b;
  b.Update(true, true, 5000);
  b.Update(true, true, 5000 + HoldButton::kHoldMs);
  EXPECT(b.open());
  EXPECT(!b.Update(true, true, 9000));
  EXPECT(!b.Update(false, true, 9010));  // no press for the game
  EXPECT(!b.tapped(9010));
  EXPECT(!b.open());
  EXPECT(!b.Update(false, true, 9020));
}

void TestNotAllowed() {
  HoldButton b;  // in a car, say: the game's own button
  EXPECT(b.Update(true, false, 10));
  EXPECT(b.Update(true, true, 500));  // and stays it until let go
  EXPECT(!b.open());
  EXPECT(!b.Update(false, true, 510));
  // Shut under the button: held on, it is neither a press nor opens again.
  b.Update(true, true, 1000);
  b.Update(true, true, 1300);
  EXPECT(b.open());
  EXPECT(!b.Update(true, false, 1310));
  EXPECT(!b.open());
  EXPECT(!b.Update(true, true, 2000));
  EXPECT(!b.open());
  EXPECT(!b.Update(false, true, 2010));
  // A cutscene while it is not yet known: the game's.
  b.Update(true, true, 3000);
  EXPECT(b.Update(true, false, 3050));
}

void TestQuickSwap() {
  HoldButton b;  // LB and the d-pad: the game's quick swap
  EXPECT(!b.Update(true, true, 100));
  EXPECT(b.GiveBack());
  EXPECT(b.Update(true, true, 110));
  EXPECT(b.Update(true, true, 900));
  EXPECT(!b.open());
  EXPECT(!b.Update(false, true, 910));
  b.Update(true, true, 2000);
  b.Update(true, true, 2300);
  EXPECT(b.open() && !b.GiveBack() && b.open());  // the d-pad in the wheel
}

void TestTap() {
  EXPECT(TapTakes(14, 14, true) == 0);
  EXPECT(TapTakes(0, 14, true) == 14);
  EXPECT(TapTakes(0, 14, false) == -1);  // used up meanwhile
  EXPECT(TapTakes(0, 0, true) == -1);
}

void TestEdge() {
  auto at = [](float parts, int now) {  // clockwise from the top
    const float a = parts * 2 * 3.14159265f / kParts;
    return PartAt(std::sin(a), std::cos(a), 0.5f, now);
  };
  EXPECT(at(0.55f, 0) == 0 && at(0.55f, 1) == 1 && at(0.55f, -1) == 1);
  EXPECT(at(0.60f, 0) == 1);
  EXPECT(at(7.45f, 0) == 0 && at(7.45f, 7) == 7 && at(7.40f, 0) == 7);  // across the top
  EXPECT(at(4.0f, 0) == 4);
  EXPECT(PartAt(0.1f, 0.1f, 0.5f, 3) == -1);
}

void TestPlaces() {
  EXPECT(PlaceAt(0, -1, 0.5f, 21, -1) == 0);  // off, at the bottom
  EXPECT(PlaceAt(-0.3f, -1, 0.5f, 21, -1) == 1);  // on from it clockwise: to the left
  EXPECT(PlaceAt(0.3f, -1, 0.5f, 21, -1) == 20);
  EXPECT(PlaceAt(0, 1, 0.5f, 20, -1) == 10 && PlaceAt(-1, 0, 0.5f, 20, -1) == 5);
  EXPECT(PlaceAt(0.1f, 0.1f, 0.5f, 20, 3) == -1 && PlaceAt(0, 1, 0.5f, 0, -1) == -1);
  for (int count : {1, 2, 13, 24})
    for (int i = 0; i < count; i++) {
      auto at = [&](float place, int now) {
        const float a = 3.14159265f + place * 2 * 3.14159265f / float(count);
        return PlaceAt(std::sin(a), std::cos(a), 0.5f, count, now);
      };
      EXPECT(at(float(i), -1) == i && at(float(i), (i + count / 2) % count) == i);
      EXPECT(at(float(i) + 0.55f, i) == i && at(float(i) - 0.55f, i) == i);  // a little past its edge
    }
}

void TestBars() {
  std::map<int, Weapon> w;
  ReadWeaponInfo(R"(<weapon type="PISTOL"><data slot="HANDGUN" weaponrange="50.0"><damage base="25"/><aiming accuracy="0.5"/></data></weapon>
<weapon type="SHOTGUN"><data slot="SHOTGUN" weaponrange="35.0"><damage base="20"/><aiming accuracy="0.08"/></data></weapon>
<weapon type="EPISODIC_10"><data slot="SHOTGUN" weaponrange="70.0"><damage base="30"/><aiming accuracy="0.7" pellets="1"/></data></weapon>
<weapon type="M40a1"><data slot="SNIPER" weaponrange="1500.0"><damage base="20" fps="75"/><aiming accuracy="10.0" accuracyfps="0.0"/></data></weapon>
<weapon type="RLAUNCHER"><data slot="HEAVY" firetype="PROJECTILE" weaponrange="100.0"><damage networkpedmod="1.0"/><aiming accuracy="1.0"/></data></weapon>)",
                 &w);
  const Bars pistol = BarsOf(w[7]), shotgun = BarsOf(w[10]), slug = BarsOf(w[30]), sniper = BarsOf(w[17]);
  EXPECT(shotgun.v[0] > sniper.v[0] && sniper.v[0] > slug.v[0] && slug.v[0] > pistol.v[0]);
  EXPECT(sniper.v[1] == 1 && pistol.v[1] < 1 && slug.v[1] < pistol.v[1]);  // less stray, more accurate
  EXPECT(shotgun.v[1] < 0);
  EXPECT(sniper.v[2] > pistol.v[2]);
  EXPECT(HasBars(w[7]) && !HasBars(w[18]));  // a rocket's damage is not in the data
}

void TestHints() {
  auto names = [](const std::u16string& s) {
    return HintNamesButton([&](int i) { return size_t(i) < s.size() ? uint32_t(s[size_t(i)]) : 0u; }, 600);
  };
  EXPECT(names(u"~s~Hold ~INPUT_PICKUP~ to activate controls."));
  EXPECT(names(u"Press ~PAD_LB~ to quit."));
  EXPECT(names(u"Dr\u00FCcke ~INPUT_PICKUP~"));
  EXPECT(!names(u"Press ~INPUT_SPRINT~ to sprint."));
  EXPECT(!names(u""));
}

void TestParts() {
  EXPECT(PartAt(0, 1, 0.5f) == 0);
  EXPECT(PartAt(1, 1, 0.5f) == 1);
  EXPECT(PartAt(1, 0, 0.5f) == 2);
  EXPECT(PartAt(1, -1, 0.5f) == 3);
  EXPECT(PartAt(0, -1, 0.5f) == kHandPart);
  EXPECT(PartAt(-1, -1, 0.5f) == 5);
  EXPECT(PartAt(-1, 0, 0.5f) == 6);
  EXPECT(PartAt(-1, 1, 0.5f) == 7);
  EXPECT(PartAt(-0.3f, 1, 0.5f) == 0);  // both sides of straight up
  EXPECT(PartAt(0.3f, 1, 0.5f) == 0);
  EXPECT(PartAt(0.2f, 0.2f, 0.5f) == -1);
  EXPECT(PartOfSlot(kUnarmed) == kHandPart && PartOfSlot(kMelee) == kHandPart);
  EXPECT(PartOfSlot(kThrown) == 7 && PartOfSlot(kParachute) == kHandPart);
  EXPECT(PartOfSlot(kSpecial) == -1);
  // Fists, melee weapon, parachute: round and round, over what is not carried.
  constexpr int all[] = {0, 3, 41}, chute[] = {0, -1, 41}, fists[] = {0, -1, -1};
  EXPECT(NextHand(all, 0, 1) == 1 && NextHand(all, 1, 1) == 2 && NextHand(all, 2, 1) == 0);
  EXPECT(NextHand(all, 0, -1) == 2 && NextHand(all, 2, -1) == 1);
  EXPECT(NextHand(chute, 0, 1) == 2 && NextHand(chute, 2, 1) == 0 && NextHand(chute, 0, -1) == 2);
  EXPECT(NextHand(fists, 0, 1) == 0);
}

void TestMouse() {
  MouseStick m;
  m.Move(500, 0);
  EXPECT(PartAt(m.x, m.y, MouseStick::kLeast) == 2);
  m.Move(0, 400);  // down
  EXPECT(PartAt(m.x, m.y, MouseStick::kLeast) == kHandPart || PartAt(m.x, m.y, MouseStick::kLeast) == 3);
  EXPECT(std::hypot(m.x, m.y) <= MouseStick::kRadius + 0.01f);
}

void TestWeaponInfo() {
  std::map<int, Weapon> w;
  ReadWeaponInfo(R"(<weaponinfo><!-- <weapon type="PISTOL"> -->
    <weapon type="M4"><data slot="RIFLE" firetype="INSTANT_HIT" targetrange="65.0" weaponrange="70.0" clipsize="30"
      timebetweenshots="133"><damage base="30" networkplayermod="2.5"/><aiming accuracy="0.5"><offset x="1"/></aiming></data>
      <assets model="W_M4"><effects/></assets></weapon>
    <weapon type="FTHROWER"/>
    <weapon type="M40a1"><data slot="SNIPER"><damage base="20" fps="75"/></data><assets model="w_rifle"/></weapon>
    </weaponinfo>)", &w);
  EXPECT(w.size() == 2);
  EXPECT(w.count(15) && w[15].slot == kRifle && w[15].model == "w_m4" && w[15].clip == 30 && w[15].range == 70);
  EXPECT(w.count(17) && w[17].damage == 75 && w[17].model == "w_rifle");
  // An episode's file: its own weapons, and changes to the game's.
  ReadWeaponInfo(R"(<weapon type="EPISODIC_9"><data slot="HANDGUN"/><assets model="w_e2_44amag"/></weapon>
                    <weapon type="M4"><data slot="RIFLE"/><assets model="other"/></weapon>)", &w);
  EXPECT(w.size() == 3 && w[29].slot == kHandgun && w[15].model == "other");
  EXPECT(WeaponNumber("EPISODIC_25") == -1 && WeaponNumber("OBJECT") == -1 && WeaponNumber("rlauncher") == 18);
  EXPECT(NameOf("w_m4", true) == std::string("Karabiner") && NameOf("w_m4", false) == std::string("Carbine Rifle"));
  EXPECT(!NameOf("w_none", false));
}

void TestAmmo() {
  EXPECT(AmmoOf(170, 17, -1, kHandgun).rest == 153 && AmmoOf(170, 17, -1, kHandgun).clip == 17);
  EXPECT(AmmoOf(170, 17, 4, kHandgun).rest == 166 && AmmoOf(170, 17, 4, kHandgun).clip == 4);
  EXPECT(AmmoOf(9, 17, -1, kHandgun).rest == 0 && AmmoOf(9, 17, -1, kHandgun).clip == 9);
  EXPECT(AmmoOf(6, 1, -1, kThrown).rest == 6 && AmmoOf(6, 1, -1, kThrown).clip == -1);
}

void TestWorldSound() {
  EXPECT(WorldVolume(0) == 0 && WorldPitch(0) == 0 && WorldLowPass(0) == 23900);
  EXPECT(WorldVolume(1) == -10 && WorldPitch(1) == -1200 && WorldLowPass(1) == 1500);
  EXPECT(WorldLowPass(0.5f) > 1500 && WorldLowPass(0.5f) < 23900 && WorldPitch(0.5f) == -600);
}

void TestSoundFade() {
  SoundFade f;
  for (int pick = 0; pick < 20; pick++) {  // quick picks, one after the other
    for (int i = 0; i < 11; i++) f.Update(true, 1 / 60.0f);
    EXPECT(f.now() == 0);
    for (int i = 0; i < 5; i++) f.Update(false, 1 / 60.0f);
  }
  float before = 0;
  for (int i = 0; i < 40; i++) {  // held
    f.Update(true, 1 / 60.0f);
    EXPECT(f.now() >= before && f.now() - before < 0.1f);
    before = f.now();
  }
  EXPECT(f.now() == 1);
  f.Update(false, 0.1f);
  EXPECT(f.now() > 0 && f.now() < 1);
  before = f.now();
  f.Update(true, 1 / 60.0f);  // open again: on from there, without the wait
  EXPECT(f.now() > before);
  for (int i = 0; i < 20; i++) f.Update(false, 1 / 60.0f);
  EXPECT(f.now() == 0);
}

// Every mark of the games' own animations is seen in a frame before the one
// that ends them, at any frame rate and wherever in a frame they begin.
void TestSwapRate() {
  EXPECT(SwapRate(2.25f, 1 / 60.0f) == 2.25f && SwapRate(1, 1 / 60.0f) == 1);
  EXPECT(SwapRate(2.25f, 1 / 15.0f) < 2.25f && SwapRate(2.25f, 1 / 5.0f) == 1);
  struct Anim {
    int frames, mark;
  };
  // Frames and mark, from anim.img of GTA IV and both episodes.
  constexpr Anim kAnims[] = {{18, 12}, {23, 9},   {24, 6},   {24, 12},  {31, 11},  {30, 21},
                             {30, 7},  {23, 7},  {23, 8},  {30, 13}, {30, 18}, {33, 18}};
  for (const Anim& a : kAnims)
    for (int fps = 10; fps <= 300; fps++)
      for (float draw : {1.0f, 2.25f, 4.0f})
        for (int begin = 0; begin < 8; begin++) {
          const float step = 1.0f / float(fps), by = SwapRate(draw, step) * step * 30;
          float at = by * float(begin) / 8;
          bool seen = false;
          while (at + by < float(a.frames)) {
            at += by;
            seen |= at >= float(a.mark);
          }
          EXPECT(seen);
        }
}

}  // namespace

int main() {
  TestShortPress();
  TestHold();
  TestNotAllowed();
  TestQuickSwap();
  TestTap();
  TestEdge();
  TestPlaces();
  TestBars();
  TestHints();
  TestParts();
  TestMouse();
  TestWeaponInfo();
  TestAmmo();
  TestWorldSound();
  TestSoundFade();
  TestSwapRate();
  if (!g_failures) std::puts("weapon_wheel_test: ok");
  return g_failures != 0;
}
