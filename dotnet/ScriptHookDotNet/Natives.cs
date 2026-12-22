// Made from the names, hashes and signatures of the natives in natives.txt.
namespace GTA {

internal static class Nat {
  internal static void ABORT_ALL_GARAGE_ACTIVITY() {
    Bridge.Begin(0x5DB95843);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ACTIVATE_SAVE_MENU() {
    Bridge.Begin(0x78AC735F);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ACTIVATE_SCRIPTED_CAMS(In p0, In p1) {
    Bridge.Begin(0x3EBE11B9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ADD_ARMOUR_TO_CHAR(In p0, In p1) {
    Bridge.Begin(0x1C623537);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ADD_BLIP_FOR_CAR<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x6D21564D);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void ADD_BLIP_FOR_CHAR<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x19A64C5D);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void ADD_BLIP_FOR_CONTACT<T3>(In p0, In p1, In p2, ref T3 p3) where T3 : unmanaged {
    Bridge.Begin(0x7C671162);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void ADD_BLIP_FOR_COORD<T3>(In p0, In p1, In p2, ref T3 p3) where T3 : unmanaged {
    Bridge.Begin(0x3E7D3074);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void ADD_BLIP_FOR_OBJECT<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x70CC1487);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void ADD_BLIP_FOR_PICKUP<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x04F567FB);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void ADD_CHAR_DECISION_MAKER_EVENT_RESPONSE(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8) {
    Bridge.Begin(0x65536ECF);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ADD_EXPLOSION(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7) {
    Bridge.Begin(0x32DA5E3A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ADD_OBJECT_TO_INTERIOR_ROOM_BY_KEY(In p0, In p1) {
    Bridge.Begin(0x67D83807);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ADD_PICKUP_TO_INTERIOR_ROOM_BY_KEY(In p0, In p1) {
    Bridge.Begin(0x198B786F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ADD_SCORE(In p0, In p1) {
    Bridge.Begin(0x537379A8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ALLOW_EMERGENCY_SERVICES(In p0) {
    Bridge.Begin(0x69A72C50);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ALLOW_GANG_RELATIONSHIPS_TO_BE_CHANGED_BY_NEXT_COMMAND(In p0) {
    Bridge.Begin(0x585157FE);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ALTER_WANTED_LEVEL(In p0, In p1) {
    Bridge.Begin(0x60C80EC9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void APPLY_FORCE_TO_CAR(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8, In p9, In p10, In p11) {
    Bridge.Begin(0x434611A3);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Value(p9);
    Bridge.Value(p10);
    Bridge.Value(p11);
    Bridge.Go();
    Bridge.End();
  }
  internal static void APPLY_FORCE_TO_OBJECT(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8, In p9, In p10, In p11) {
    Bridge.Begin(0x438F6ECB);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Value(p9);
    Bridge.Value(p10);
    Bridge.Value(p11);
    Bridge.Go();
    Bridge.End();
  }
  internal static void APPLY_FORCE_TO_PED(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8, In p9, In p10, In p11) {
    Bridge.Begin(0x7305301D);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Value(p9);
    Bridge.Value(p10);
    Bridge.Value(p11);
    Bridge.Go();
    Bridge.End();
  }
  internal static void APPLY_WANTED_LEVEL_CHANGE_NOW(In p0) {
    Bridge.Begin(0x705A6ED9);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ATTACH_OBJECT_TO_CAR(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8) {
    Bridge.Begin(0x7E81412A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ATTACH_OBJECT_TO_PED(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8, In p9) {
    Bridge.Begin(0x577A699E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Value(p9);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ATTACH_PED_TO_CAR(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8, In p9) {
    Bridge.Begin(0x3EFC1A7D);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Value(p9);
    Bridge.Go();
    Bridge.End();
  }
  internal static void BEGIN_CHAR_SEARCH_CRITERIA() {
    Bridge.Begin(0x43F86230);
    Bridge.Go();
    Bridge.End();
  }
  internal static void BLOCK_CHAR_GESTURE_ANIMS(In p0, In p1) {
    Bridge.Begin(0x1C144E4E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void BLOCK_PED_WEAPON_SWITCHING(In p0, In p1) {
    Bridge.Begin(0x315238D5);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void BREAK_CAR_DOOR(In p0, In p1, In p2) {
    Bridge.Begin(0x18BD071B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void BURST_CAR_TYRE(In p0, In p1) {
    Bridge.Begin(0x690D344F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static bool CAM_IS_SPHERE_VISIBLE(In p0, In p1, In p2, In p3, In p4) {
    Bridge.Begin(0x2D5611D4);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void CANCEL_CURRENTLY_PLAYING_AMBIENT_SPEECH(In p0) {
    Bridge.Begin(0x495D445F);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static bool CAN_PLAYER_START_MISSION(In p0) {
    Bridge.Begin(0x02A235D0);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void CHANGE_BLIP_ALPHA(In p0, In p1) {
    Bridge.Begin(0x2FB14E41);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CHANGE_BLIP_COLOUR(In p0, In p1) {
    Bridge.Begin(0x1D8800E3);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CHANGE_BLIP_DISPLAY(In p0, In p1) {
    Bridge.Begin(0x3ACC1794);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CHANGE_BLIP_NAME_FROM_ASCII(In p0, In p1) {
    Bridge.Begin(0x6C9F2330);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CHANGE_BLIP_PRIORITY(In p0, In p1) {
    Bridge.Begin(0x69EC0E70);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CHANGE_BLIP_SCALE(In p0, In p1) {
    Bridge.Begin(0x44D349D9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CHANGE_BLIP_SPRITE(In p0, In p1) {
    Bridge.Begin(0x6A90123D);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CHANGE_CAR_COLOUR(In p0, In p1, In p2) {
    Bridge.Begin(0x06441EAF);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CHANGE_GARAGE_TYPE(In p0, In p1) {
    Bridge.Begin(0x6E0A438A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CHANGE_PLAYER_MODEL(In p0, In p1) {
    Bridge.Begin(0x232F1A85);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static bool CHECK_NM_FEEDBACK(In p0, In p1, In p2) {
    Bridge.Begin(0x7C4C63EF);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void CLEAR_CHAR_SECONDARY_TASK(In p0) {
    Bridge.Begin(0x7FC96DD5);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CLEAR_CHAR_TASKS(In p0) {
    Bridge.Begin(0x4AB470F3);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CLEAR_CHAR_TASKS_IMMEDIATELY(In p0) {
    Bridge.Begin(0x3C116620);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CLEAR_WANTED_LEVEL(In p0) {
    Bridge.Begin(0x205622AC);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CLOSE_ALL_CAR_DOORS(In p0) {
    Bridge.Begin(0x56B8674F);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CLOSE_GARAGE(In p0) {
    Bridge.Begin(0x5C083072);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CLOSE_SEQUENCE_TASK(In p0) {
    Bridge.Begin(0x016C1B04);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CONTROL_CAR_DOOR(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x194F76D4);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static int CONVERT_INT_TO_PLAYERINDEX(In p0) {
    Bridge.Begin(0x5996315E);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static void COPY_CHAR_DECISION_MAKER<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x1BB41B75);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void COPY_COMBAT_DECISION_MAKER<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x062E0076);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void COPY_GROUP_CHAR_DECISION_MAKER<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x472E65D6);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void COPY_GROUP_COMBAT_DECISION_MAKER<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x17002E03);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void CREATE_CAM<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x694A0DC1);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void CREATE_CAR<T4>(In p0, In p1, In p2, In p3, ref T4 p4, In p5) where T4 : unmanaged {
    Bridge.Begin(0x2F1D6843);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Ref(ref p4);
    Bridge.Value(p5);
    Bridge.Go();
    p4 = Bridge.Back<T4>(4);
    Bridge.End();
  }
  internal static void CREATE_CHAR<T5>(In p0, In p1, In p2, In p3, In p4, ref T5 p5, In p6) where T5 : unmanaged {
    Bridge.Begin(0x4A673763);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Ref(ref p5);
    Bridge.Value(p6);
    Bridge.Go();
    p5 = Bridge.Back<T5>(5);
    Bridge.End();
  }
  internal static void CREATE_CHAR_AS_PASSENGER<T4>(In p0, In p1, In p2, In p3, ref T4 p4) where T4 : unmanaged {
    Bridge.Begin(0x442B1C1D);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Ref(ref p4);
    Bridge.Go();
    p4 = Bridge.Back<T4>(4);
    Bridge.End();
  }
  internal static void CREATE_CHAR_INSIDE_CAR<T3>(In p0, In p1, In p2, ref T3 p3) where T3 : unmanaged {
    Bridge.Begin(0x2702274D);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void CREATE_GROUP<T1>(In p0, ref T1 p1, In p2) where T1 : unmanaged {
    Bridge.Begin(0x78300C0C);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Value(p2);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void CREATE_MISSION_TRAIN<T5>(In p0, In p1, In p2, In p3, In p4, ref T5 p5) where T5 : unmanaged {
    Bridge.Begin(0x0DDD70AE);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Ref(ref p5);
    Bridge.Go();
    p5 = Bridge.Back<T5>(5);
    Bridge.End();
  }
  internal static void CREATE_MONEY_PICKUP<T5>(In p0, In p1, In p2, In p3, In p4, ref T5 p5) where T5 : unmanaged {
    Bridge.Begin(0x019A0068);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Ref(ref p5);
    Bridge.Go();
    p5 = Bridge.Back<T5>(5);
    Bridge.End();
  }
  internal static void CREATE_NM_MESSAGE(In p0, In p1) {
    Bridge.Begin(0x22AA010C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void CREATE_OBJECT<T4>(In p0, In p1, In p2, In p3, ref T4 p4, In p5) where T4 : unmanaged {
    Bridge.Begin(0x4DE152A0);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Ref(ref p4);
    Bridge.Value(p5);
    Bridge.Go();
    p4 = Bridge.Back<T4>(4);
    Bridge.End();
  }
  internal static void CREATE_PICKUP<T5>(In p0, In p1, In p2, In p3, In p4, ref T5 p5, In p6) where T5 : unmanaged {
    Bridge.Begin(0x7E2868D4);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Ref(ref p5);
    Bridge.Value(p6);
    Bridge.Go();
    p5 = Bridge.Back<T5>(5);
    Bridge.End();
  }
  internal static void CREATE_PICKUP_ROTATE<T9>(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8, ref T9 p9) where T9 : unmanaged {
    Bridge.Begin(0x675E5940);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Ref(ref p9);
    Bridge.Go();
    p9 = Bridge.Back<T9>(9);
    Bridge.End();
  }
  internal static void CREATE_PICKUP_WITH_AMMO<T6>(In p0, In p1, In p2, In p3, In p4, In p5, ref T6 p6) where T6 : unmanaged {
    Bridge.Begin(0x1F736F00);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Ref(ref p6);
    Bridge.Go();
    p6 = Bridge.Back<T6>(6);
    Bridge.End();
  }
  internal static void CREATE_RANDOM_CHAR<T3>(In p0, In p1, In p2, ref T3 p3) where T3 : unmanaged {
    Bridge.Begin(0x375D6223);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void CREATE_RANDOM_CHAR_AS_DRIVER<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x31CD5F18);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void CREATE_RANDOM_CHAR_AS_PASSENGER<T2>(In p0, In p1, ref T2 p2) where T2 : unmanaged {
    Bridge.Begin(0x46D01849);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static void CREATE_RANDOM_FEMALE_CHAR<T3>(In p0, In p1, In p2, ref T3 p3) where T3 : unmanaged {
    Bridge.Begin(0x1A920C02);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void CREATE_RANDOM_MALE_CHAR<T3>(In p0, In p1, In p2, ref T3 p3) where T3 : unmanaged {
    Bridge.Begin(0x2FC728BB);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void DELETE_CAR<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x7F71342D);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void DELETE_CHAR<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x0E3B49BF);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void DELETE_OBJECT<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x62FE6290);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void DESTROY_CAM(In p0) {
    Bridge.Begin(0x14334EEE);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void DETACH_OBJECT(In p0, In p1) {
    Bridge.Begin(0x05C87C26);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void DETACH_PED(In p0, In p1) {
    Bridge.Begin(0x2CD52C5C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static bool DOES_BLIP_EXIST(In p0) {
    Bridge.Begin(0x590A6FF4);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool DOES_CAM_EXIST(In p0) {
    Bridge.Begin(0x46953225);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool DOES_CHAR_EXIST(In p0) {
    Bridge.Begin(0x46531797);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool DOES_DECISION_MAKER_EXIST(In p0) {
    Bridge.Begin(0x66D53314);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool DOES_GROUP_EXIST(In p0) {
    Bridge.Begin(0x3D385F6D);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool DOES_OBJECT_EXIST(In p0) {
    Bridge.Begin(0x6DAB78CD);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool DOES_PICKUP_EXIST(In p0) {
    Bridge.Begin(0x7B567F1A);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool DOES_SCRIPT_EXIST(In p0) {
    Bridge.Begin(0x1D1B266B);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool DOES_SCRIPT_FIRE_EXIST(In p0) {
    Bridge.Begin(0x637E1D42);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool DOES_VEHICLE_EXIST(In p0) {
    Bridge.Begin(0x67A42263);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void DO_AUTO_SAVE() {
    Bridge.Begin(0x09B85174);
    Bridge.Go();
    Bridge.End();
  }
  internal static void DO_SCREEN_FADE_IN(In p0) {
    Bridge.Begin(0x04D72200);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void DO_SCREEN_FADE_OUT(In p0) {
    Bridge.Begin(0x65DE621C);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void DRAW_CHECKPOINT_WITH_ALPHA(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7) {
    Bridge.Begin(0x26810BE3);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Go();
    Bridge.End();
  }
  internal static void DRAW_LIGHT_WITH_RANGE(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7) {
    Bridge.Begin(0x30D27EB1);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Go();
    Bridge.End();
  }
  internal static void ENABLE_MAX_AMMO_CAP(In p0) {
    Bridge.Begin(0x7E657B56);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void END_CHAR_SEARCH_CRITERIA() {
    Bridge.Begin(0x5ECF404A);
    Bridge.Go();
    Bridge.End();
  }
  internal static void EXPLODE_CAR(In p0, In p1, In p2) {
    Bridge.Begin(0x505518A2);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void EXTINGUISH_CAR_FIRE(In p0) {
    Bridge.Begin(0x63A40F58);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void EXTINGUISH_CHAR_FIRE(In p0) {
    Bridge.Begin(0x5D786EEE);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void EXTINGUISH_FIRE_AT_POINT(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x35A97B73);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void EXTINGUISH_OBJECT_FIRE(In p0) {
    Bridge.Begin(0x5FBC5FFF);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FIND_STREET_NAME_AT_POSITION<T3, T4>(In p0, In p1, In p2, ref T3 p3, ref T4 p4) where T3 : unmanaged where T4 : unmanaged {
    Bridge.Begin(0x49763A4F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Ref(ref p3);
    Bridge.Ref(ref p4);
    Bridge.Go();
    p3 = Bridge.Back<T3>(3);
    p4 = Bridge.Back<T4>(4);
    Bridge.End();
  }
  internal static void FIRE_PED_WEAPON(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x25BB7D67);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FIX_CAR(In p0) {
    Bridge.Begin(0x3D562F78);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FIX_CAR_TYRE(In p0, In p1) {
    Bridge.Begin(0x0FDA7965);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FORCE_CHAR_TO_DROP_WEAPON(In p0) {
    Bridge.Begin(0x214C5455);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FORCE_PED_TO_FLEE_WHILST_DRIVING_VEHICLE(In p0, In p1) {
    Bridge.Begin(0x2FED14F5);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FORCE_TIME_OF_DAY(In p0, In p1) {
    Bridge.Begin(0x0B9B5070);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FORCE_WEATHER(In p0) {
    Bridge.Begin(0x7EFB5077);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FORCE_WEATHER_NOW(In p0) {
    Bridge.Begin(0x63737D31);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FREEZE_CAR_POSITION(In p0, In p1) {
    Bridge.Begin(0x295C4C52);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FREEZE_CHAR_POSITION(In p0, In p1) {
    Bridge.Begin(0x20266A86);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void FREEZE_OBJECT_POSITION(In p0, In p1) {
    Bridge.Begin(0x7CA8382B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void GET_AMMO_IN_CHAR_WEAPON<T2>(In p0, In p1, ref T2 p2) where T2 : unmanaged {
    Bridge.Begin(0x23E140A9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static bool GET_AMMO_IN_CLIP<T2>(In p0, In p1, ref T2 p2) where T2 : unmanaged {
    Bridge.Begin(0x612C748F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p2 = Bridge.Back<T2>(2);
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void GET_BLIP_COLOUR<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x59B425DA);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_BLIP_COORDS<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x4C1E75DB);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static int GET_BLIP_INFO_ID_CAR_INDEX(In p0) {
    Bridge.Begin(0x566D04C2);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static uint GET_BLIP_INFO_ID_DISPLAY(In p0) {
    Bridge.Begin(0x1B731C3F);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static int GET_BLIP_INFO_ID_OBJECT_INDEX(In p0) {
    Bridge.Begin(0x7B05072C);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static int GET_BLIP_INFO_ID_PED_INDEX(In p0) {
    Bridge.Begin(0x5FD47B45);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static int GET_BLIP_INFO_ID_PICKUP_INDEX(In p0) {
    Bridge.Begin(0x059E3BEB);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static uint GET_BLIP_INFO_ID_TYPE(In p0) {
    Bridge.Begin(0x6A9E5CE5);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static uint GET_BLIP_SPRITE(In p0) {
    Bridge.Begin(0x30B1316B);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_CAM_FOV<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x7BF4652D);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CAM_POS<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x60C22E93);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void GET_CAM_ROT<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x51A06698);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void GET_CAR_CHAR_IS_USING<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x1B067237);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CAR_COLOURS<T1, T2>(In p0, ref T1 p1, ref T2 p2) where T1 : unmanaged where T2 : unmanaged {
    Bridge.Begin(0x6CAC3D62);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static void GET_CAR_COORDINATES<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x2D432EAB);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void GET_CAR_DOOR_LOCK_STATUS<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x774426C2);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CAR_HEADING<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x46803CFA);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CAR_HEALTH<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x4D417CD3);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CAR_MODEL<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x5FF84497);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CAR_SPEED<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x16DD2D00);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CHAR_ANIM_CURRENT_TIME<T3>(In p0, In p1, In p2, ref T3 p3) where T3 : unmanaged {
    Bridge.Begin(0x555D3B8C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void GET_CHAR_ARMOUR<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x3C756E54);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CHAR_COORDINATES<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x2B5C06E6);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static uint GET_CHAR_DRAWABLE_VARIATION(In p0, In p1) {
    Bridge.Begin(0x1A1A6D83);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_CHAR_HEADING<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x057A3AC7);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CHAR_HEALTH<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x4B6C2256);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CHAR_HEIGHT_ABOVE_GROUND<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x79973C5A);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_CHAR_IN_CAR_PASSENGER_SEAT<T2>(In p0, In p1, ref T2 p2) where T2 : unmanaged {
    Bridge.Begin(0x5E756B51);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static void GET_CHAR_MODEL<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x0A3D60CE);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static uint GET_CHAR_MONEY(In p0) {
    Bridge.Begin(0x7D675993);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_CHAR_PROP_INDEX<T2>(In p0, In p1, ref T2 p2) where T2 : unmanaged {
    Bridge.Begin(0x3AC85DB1);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static uint GET_CHAR_TEXTURE_VARIATION(In p0, In p1) {
    Bridge.Begin(0x3A7B78C5);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_CHAR_VELOCITY<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x3B977FD4);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void GET_CHAR_WEAPON_IN_SLOT<T2, T3, T4>(In p0, In p1, ref T2 p2, ref T3 p3, ref T4 p4) where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged {
    Bridge.Begin(0x74EC7580);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Ref(ref p4);
    Bridge.Go();
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    p4 = Bridge.Back<T4>(4);
    Bridge.End();
  }
  internal static bool GET_CLOSEST_CHAR<T6>(In p0, In p1, In p2, In p3, In p4, In p5, ref T6 p6) where T6 : unmanaged {
    Bridge.Begin(0x0F4B0239);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Ref(ref p6);
    Bridge.Go();
    p6 = Bridge.Back<T6>(6);
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void GET_CURRENT_BASIC_COP_MODEL<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x1B305900);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void GET_CURRENT_BASIC_POLICE_CAR_MODEL<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x76901A85);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static bool GET_CURRENT_CHAR_WEAPON<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x5AB8289F);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void GET_CURRENT_COP_MODEL<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x018B2055);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void GET_CURRENT_DATE<T0, T1>(ref T0 p0, ref T1 p1) where T0 : unmanaged where T1 : unmanaged {
    Bridge.Begin(0x2E5B068F);
    Bridge.Ref(ref p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static uint GET_CURRENT_EPISODE() {
    Bridge.Begin(0x7D7619D2);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_CURRENT_POLICE_CAR_MODEL<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x20A53B7F);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void GET_CURRENT_TAXI_CAR_MODEL<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x1D6D767E);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void GET_CURRENT_WEATHER<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x27E421EA);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static string GET_DISPLAY_NAME_FROM_VEHICLE_MODEL(In p0) {
    Bridge.Begin(0x404E0056);
    Bridge.Value(p0);
    Bridge.Go(true);
    var r = Bridge.RS;
    Bridge.End();
    return r;
  }
  internal static void GET_DOOR_ANGLE_RATIO<T2>(In p0, In p1, ref T2 p2) where T2 : unmanaged {
    Bridge.Begin(0x44EA2669);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static void GET_DRIVER_OF_CAR<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x22457083);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static float GET_ENGINE_HEALTH(In p0) {
    Bridge.Begin(0x2B0A05E0);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RF;
    Bridge.End();
    return r;
  }
  internal static void GET_EXTRA_CAR_COLOURS<T1, T2>(In p0, ref T1 p1, ref T2 p2) where T1 : unmanaged where T2 : unmanaged {
    Bridge.Begin(0x25B87BCA);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static int GET_FIRST_BLIP_INFO_ID(In p0) {
    Bridge.Begin(0x3BD729E9);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static float GET_FLOAT_STAT(In p0) {
    Bridge.Begin(0x1D801FC0);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RF;
    Bridge.End();
    return r;
  }
  internal static void GET_FRAME_TIME<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x206420A6);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void GET_GAME_CAM_CHILD<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x588F6BC0);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void GET_GAME_TIMER<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x022B2DA9);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static int GET_GROUND_Z_FOR_3D_COORD<T3>(In p0, In p1, In p2, ref T3 p3) where T3 : unmanaged {
    Bridge.Begin(0x6D902EE3);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p3 = Bridge.Back<T3>(3);
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static void GET_GROUP_LEADER<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x5DBB46B5);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_GROUP_MEMBER<T2>(In p0, In p1, ref T2 p2) where T2 : unmanaged {
    Bridge.Begin(0x2FF90FF5);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static void GET_GROUP_SIZE<T1, T2>(In p0, ref T1 p1, ref T2 p2) where T1 : unmanaged where T2 : unmanaged {
    Bridge.Begin(0x45EE4E9A);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static uint GET_HASH_KEY(In p0) {
    Bridge.Begin(0x68FF7165);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_INTERIOR_FROM_CAR<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x25714BE4);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_INTERIOR_FROM_CHAR<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x028227F7);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static uint GET_INT_STAT(In p0) {
    Bridge.Begin(0x48994D58);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_KEYBOARD_MOVE_INPUT<T0, T1>(ref T0 p0, ref T1 p1) where T0 : unmanaged where T1 : unmanaged {
    Bridge.Begin(0x4AF73456);
    Bridge.Ref(ref p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_KEY_FOR_CAR_IN_ROOM<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x0E390571);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_KEY_FOR_CHAR_IN_ROOM<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x266D0801);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static uint GET_MAP_AREA_FROM_COORDS(In p0, In p1, In p2) {
    Bridge.Begin(0x5ED33D46);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_MAXIMUM_NUMBER_OF_PASSENGERS<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x554014F1);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static bool GET_MAX_AMMO<T2>(In p0, In p1, ref T2 p2) where T2 : unmanaged {
    Bridge.Begin(0x7C6968F8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p2 = Bridge.Back<T2>(2);
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void GET_MAX_AMMO_IN_CLIP<T2>(In p0, In p1, ref T2 p2) where T2 : unmanaged {
    Bridge.Begin(0x01794A3C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static void GET_MODEL_DIMENSIONS<T1, T2>(In p0, ref T1 p1, ref T2 p2) where T1 : unmanaged where T2 : unmanaged {
    Bridge.Begin(0x191B7021);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static void GET_MOUSE_INPUT<T0, T1>(ref T0 p0, ref T1 p1) where T0 : unmanaged where T1 : unmanaged {
    Bridge.Begin(0x447B154B);
    Bridge.Ref(ref p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static float GET_MOUSE_SENSITIVITY() {
    Bridge.Begin(0x41401D46);
    Bridge.Go();
    var r = Bridge.RF;
    Bridge.End();
    return r;
  }
  internal static string GET_NAME_OF_INFO_ZONE(In p0, In p1, In p2) {
    Bridge.Begin(0x5CAD7949);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go(true);
    var r = Bridge.RS;
    Bridge.End();
    return r;
  }
  internal static int GET_NEXT_BLIP_INFO_ID(In p0) {
    Bridge.Begin(0x154932F0);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static int GET_NO_OF_PLAYERS_IN_TEAM(In p0) {
    Bridge.Begin(0x1CFD32E5);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static bool GET_NTH_CLOSEST_CAR_NODE_WITH_HEADING<T4, T5, T6, T7>(In p0, In p1, In p2, In p3, ref T4 p4, ref T5 p5, ref T6 p6, ref T7 p7) where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged {
    Bridge.Begin(0x1F6B3FF0);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Ref(ref p4);
    Bridge.Ref(ref p5);
    Bridge.Ref(ref p6);
    Bridge.Ref(ref p7);
    Bridge.Go();
    p4 = Bridge.Back<T4>(4);
    p5 = Bridge.Back<T5>(5);
    p6 = Bridge.Back<T6>(6);
    p7 = Bridge.Back<T7>(7);
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool GET_NTH_CLOSEST_CAR_NODE_WITH_HEADING_ON_ISLAND<T5, T6, T7, T8, T9>(In p0, In p1, In p2, In p3, In p4, ref T5 p5, ref T6 p6, ref T7 p7, ref T8 p8, ref T9 p9) where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged {
    Bridge.Begin(0x59DB1AD1);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Ref(ref p5);
    Bridge.Ref(ref p6);
    Bridge.Ref(ref p7);
    Bridge.Ref(ref p8);
    Bridge.Ref(ref p9);
    Bridge.Go();
    p5 = Bridge.Back<T5>(5);
    p6 = Bridge.Back<T6>(6);
    p7 = Bridge.Back<T7>(7);
    p8 = Bridge.Back<T8>(8);
    p9 = Bridge.Back<T9>(9);
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static uint GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS(In p0, In p1) {
    Bridge.Begin(0x3C293296);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static uint GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(In p0, In p1, In p2) {
    Bridge.Begin(0x06C4113E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static uint GET_NUMBER_OF_INSTANCES_OF_STREAMED_SCRIPT(In p0) {
    Bridge.Begin(0x5A1C52C7);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static uint GET_NUMBER_OF_PLAYERS() {
    Bridge.Begin(0x62405882);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_OBJECT_COORDINATES<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x49DA4F9E);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void GET_OBJECT_HEADING<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x791D1778);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_OBJECT_MODEL<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x5CC55619);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_OBJECT_QUATERNION<T1, T2, T3, T4>(In p0, ref T1 p1, ref T2 p2, ref T3 p3, ref T4 p4) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged {
    Bridge.Begin(0x0F731898);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Ref(ref p4);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    p4 = Bridge.Back<T4>(4);
    Bridge.End();
  }
  internal static void GET_OBJECT_VELOCITY<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x06D651A7);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void GET_OFFSET_FROM_CAR_GIVEN_WORLD_COORDS<T4, T5, T6>(In p0, In p1, In p2, In p3, ref T4 p4, ref T5 p5, ref T6 p6) where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged {
    Bridge.Begin(0x373B213C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Ref(ref p4);
    Bridge.Ref(ref p5);
    Bridge.Ref(ref p6);
    Bridge.Go();
    p4 = Bridge.Back<T4>(4);
    p5 = Bridge.Back<T5>(5);
    p6 = Bridge.Back<T6>(6);
    Bridge.End();
  }
  internal static void GET_OFFSET_FROM_CAR_IN_WORLD_COORDS<T4, T5, T6>(In p0, In p1, In p2, In p3, ref T4 p4, ref T5 p5, ref T6 p6) where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged {
    Bridge.Begin(0x7F8D3DD9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Ref(ref p4);
    Bridge.Ref(ref p5);
    Bridge.Ref(ref p6);
    Bridge.Go();
    p4 = Bridge.Back<T4>(4);
    p5 = Bridge.Back<T5>(5);
    p6 = Bridge.Back<T6>(6);
    Bridge.End();
  }
  internal static void GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS<T4, T5, T6>(In p0, In p1, In p2, In p3, ref T4 p4, ref T5 p5, ref T6 p6) where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged {
    Bridge.Begin(0x737F24F9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Ref(ref p4);
    Bridge.Ref(ref p5);
    Bridge.Ref(ref p6);
    Bridge.Go();
    p4 = Bridge.Back<T4>(4);
    p5 = Bridge.Back<T5>(5);
    p6 = Bridge.Back<T6>(6);
    Bridge.End();
  }
  internal static void GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS<T4, T5, T6>(In p0, In p1, In p2, In p3, ref T4 p4, ref T5 p5, ref T6 p6) where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged {
    Bridge.Begin(0x449F4165);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Ref(ref p4);
    Bridge.Ref(ref p5);
    Bridge.Ref(ref p6);
    Bridge.Go();
    p4 = Bridge.Back<T4>(4);
    p5 = Bridge.Back<T5>(5);
    p6 = Bridge.Back<T6>(6);
    Bridge.End();
  }
  internal static void GET_PED_BONE_POSITION<T5>(In p0, In p1, In p2, In p3, In p4, ref T5 p5) where T5 : unmanaged {
    Bridge.Begin(0x43475BB3);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Ref(ref p5);
    Bridge.Go();
    p5 = Bridge.Back<T5>(5);
    Bridge.End();
  }
  internal static void GET_PED_TYPE<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x18F477E1);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static float GET_PETROL_TANK_HEALTH(In p0) {
    Bridge.Begin(0x2C835642);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RF;
    Bridge.End();
    return r;
  }
  internal static void GET_PICKUP_COORDINATES<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x0F636C38);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static uint GET_PLAYERSETTINGS_MODEL_CHOICE() {
    Bridge.Begin(0x116E5A1F);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_PLAYERS_LAST_CAR_NO_SAVE<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x12067E8D);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void GET_PLAYER_CHAR<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x511454A9);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_PLAYER_GROUP<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x41AB3C30);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static uint GET_PLAYER_ID() {
    Bridge.Begin(0x62E319C6);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static string GET_PLAYER_NAME(In p0) {
    Bridge.Begin(0x570F5725);
    Bridge.Value(p0);
    Bridge.Go(true);
    var r = Bridge.RS;
    Bridge.End();
    return r;
  }
  internal static uint GET_PLAYER_RADIO_STATION_INDEX() {
    Bridge.Begin(0x4E493AAF);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void GET_PLAYER_RGB_COLOUR<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x73BD71A9);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static int GET_PLAYER_TEAM(In p0) {
    Bridge.Begin(0x4C2879AD);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static void GET_POSITION_OF_ANALOGUE_STICKS<T1, T2, T3, T4>(In p0, ref T1 p1, ref T2 p2, ref T3 p3, ref T4 p4) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged {
    Bridge.Begin(0x4F7F4FAE);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Ref(ref p4);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    p4 = Bridge.Back<T4>(4);
    Bridge.End();
  }
  internal static void GET_RANDOM_CAR_MODEL_IN_MEMORY<T1, T2>(In p0, ref T1 p1, ref T2 p2) where T1 : unmanaged where T2 : unmanaged {
    Bridge.Begin(0x195C13BC);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    Bridge.End();
  }
  internal static void GET_RANDOM_CHAR_IN_AREA_OFFSET_NO_SAVE<T6>(In p0, In p1, In p2, In p3, In p4, In p5, ref T6 p6) where T6 : unmanaged {
    Bridge.Begin(0x6ED17CF8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Ref(ref p6);
    Bridge.Go();
    p6 = Bridge.Back<T6>(6);
    Bridge.End();
  }
  internal static void GET_ROOM_KEY_FROM_OBJECT<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x561509AD);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_ROOM_KEY_FROM_PICKUP<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x28045C47);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_ROOT_CAM<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x75E005F1);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static bool GET_SAFE_POSITION_FOR_CHAR<T4, T5, T6>(In p0, In p1, In p2, In p3, ref T4 p4, ref T5 p5, ref T6 p6) where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged {
    Bridge.Begin(0x5D877285);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Ref(ref p4);
    Bridge.Ref(ref p5);
    Bridge.Ref(ref p6);
    Bridge.Go();
    p4 = Bridge.Back<T4>(4);
    p5 = Bridge.Back<T5>(5);
    p6 = Bridge.Back<T6>(6);
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void GET_SCRIPT_FIRE_COORDS<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x4F256F49);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void GET_SCRIPT_RENDERTARGET_RENDER_ID<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x58296B19);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static uint GET_SOUND_ID() {
    Bridge.Begin(0x6342018A);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static string GET_STRING_FROM_HASH_KEY(In p0) {
    Bridge.Begin(0x16E14EA4);
    Bridge.Value(p0);
    Bridge.Go(true);
    var r = Bridge.RS;
    Bridge.End();
    return r;
  }
  internal static void GET_TEAM_RGB_COLOUR<T1, T2, T3>(In p0, ref T1 p1, ref T2 p2, ref T3 p3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged {
    Bridge.Begin(0x42F561F2);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    Bridge.End();
  }
  internal static void GET_TIME_OF_DAY<T0, T1>(ref T0 p0, ref T1 p1) where T0 : unmanaged where T1 : unmanaged {
    Bridge.Begin(0x384B3876);
    Bridge.Ref(ref p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_VEHICLE_DIRT_LEVEL<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x571152F5);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static float GET_VEHICLE_ENGINE_REVS(In p0) {
    Bridge.Begin(0x2FFA0249);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RF;
    Bridge.End();
    return r;
  }
  internal static void GET_VEHICLE_QUATERNION<T1, T2, T3, T4>(In p0, ref T1 p1, ref T2 p2, ref T3 p3, ref T4 p4) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged {
    Bridge.Begin(0x6C5871D6);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Ref(ref p2);
    Bridge.Ref(ref p3);
    Bridge.Ref(ref p4);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    p2 = Bridge.Back<T2>(2);
    p3 = Bridge.Back<T3>(3);
    p4 = Bridge.Back<T4>(4);
    Bridge.End();
  }
  internal static void GET_WEAPONTYPE_MODEL<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x4FE23F25);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GET_WEAPONTYPE_SLOT<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x5E4F6DE3);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void GIVE_PED_FAKE_NETWORK_NAME(In p0, In p1, In p2, In p3, In p4, In p5) {
    Bridge.Begin(0x55E0158B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Go();
    Bridge.End();
  }
  internal static void GIVE_PED_HELMET(In p0) {
    Bridge.Begin(0x07A0177D);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void GIVE_PED_PICKUP_OBJECT(In p0, In p1, In p2) {
    Bridge.Begin(0x684D1517);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void GIVE_PLAYER_RAGDOLL_CONTROL(In p0, In p1) {
    Bridge.Begin(0x5A1D7A2F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void GIVE_WEAPON_TO_CHAR(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x03E90416);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static bool HAS_CHAR_BEEN_DAMAGED_BY_CAR(In p0, In p1) {
    Bridge.Begin(0x30A65021);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool HAS_CHAR_BEEN_DAMAGED_BY_CHAR(In p0, In p1, In p2) {
    Bridge.Begin(0x1DD624A0);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool HAS_CHAR_BEEN_DAMAGED_BY_WEAPON(In p0, In p1) {
    Bridge.Begin(0x6DB26E07);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool HAS_CHAR_GOT_WEAPON(In p0, In p1) {
    Bridge.Begin(0x11F759DE);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool HAS_COLLISION_FOR_MODEL_LOADED(In p0) {
    Bridge.Begin(0x7C3939E7);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool HAS_MODEL_LOADED(In p0) {
    Bridge.Begin(0x4E61480A);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool HAS_PICKUP_BEEN_COLLECTED(In p0) {
    Bridge.Begin(0x2F2226E5);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool HAVE_ANIMS_LOADED(In p0) {
    Bridge.Begin(0x1D3F681D);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void INCREASE_PLAYER_MAX_ARMOUR(In p0, In p1) {
    Bridge.Begin(0x2232704D);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void INCREASE_PLAYER_MAX_HEALTH(In p0, In p1) {
    Bridge.Begin(0x40A703A6);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static bool IS_AMBIENT_SPEECH_PLAYING(In p0) {
    Bridge.Begin(0x032F24CB);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_BLIP_SHORT_RANGE(In p0) {
    Bridge.Begin(0x32E84B6A);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAM_ACTIVE(In p0) {
    Bridge.Begin(0x348D7AF5);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_A_MISSION_CAR(In p0) {
    Bridge.Begin(0x7A422E14);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_DEAD(In p0) {
    Bridge.Begin(0x2AAB340A);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_DOOR_DAMAGED(In p0, In p1) {
    Bridge.Begin(0x5AFE791F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_DOOR_FULLY_OPEN(In p0, In p1) {
    Bridge.Begin(0x55444602);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_IN_GARAGE_AREA(In p0, In p1) {
    Bridge.Begin(0x005868E2);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_ON_FIRE(In p0) {
    Bridge.Begin(0x189A2BB1);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_ON_SCREEN(In p0) {
    Bridge.Begin(0x59E3553F);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_PASSENGER_SEAT_FREE(In p0, In p1) {
    Bridge.Begin(0x1BDA0DA5);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_SIREN_ON(In p0) {
    Bridge.Begin(0x129A1569);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_TOUCHING_CAR(In p0, In p1) {
    Bridge.Begin(0x7B014306);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_TYRE_BURST(In p0, In p1) {
    Bridge.Begin(0x1DF623F9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_UPRIGHT(In p0) {
    Bridge.Begin(0x1A212500);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CAR_UPSIDEDOWN(In p0) {
    Bridge.Begin(0x2E291239);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_DEAD(In p0) {
    Bridge.Begin(0x6A6B4F18);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_DUCKING(In p0) {
    Bridge.Begin(0x495D6021);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_GESTURING(In p0) {
    Bridge.Begin(0x07025A4A);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_GETTING_IN_TO_A_CAR(In p0) {
    Bridge.Begin(0x5C8C2E39);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_GETTING_UP(In p0) {
    Bridge.Begin(0x4A906237);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_INJURED(In p0) {
    Bridge.Begin(0x4ECB2267);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_IN_AIR(In p0) {
    Bridge.Begin(0x23C15141);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_IN_ANY_CAR(In p0) {
    Bridge.Begin(0x71184DA3);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_IN_AREA_2D(In p0, In p1, In p2, In p3, In p4, In p5) {
    Bridge.Begin(0x7F371477);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_IN_AREA_3D(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7) {
    Bridge.Begin(0x44A30283);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_IN_CAR(In p0, In p1) {
    Bridge.Begin(0x7D037B40);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_IN_MELEE_COMBAT(In p0) {
    Bridge.Begin(0x68855BE7);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_IN_WATER(In p0) {
    Bridge.Begin(0x7B1F0130);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_MALE(In p0) {
    Bridge.Begin(0x7D76127F);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_ON_FIRE(In p0) {
    Bridge.Begin(0x358E21C5);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_ON_SCREEN(In p0) {
    Bridge.Begin(0x59471B11);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_PLAYING_ANIM(In p0, In p1, In p2) {
    Bridge.Begin(0x673E4CD2);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_SHOOTING(In p0) {
    Bridge.Begin(0x324D1594);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_SITTING_IN_ANY_CAR(In p0) {
    Bridge.Begin(0x1DBD7385);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_SITTING_IN_CAR(In p0, In p1) {
    Bridge.Begin(0x309C265B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_SWIMMING(In p0) {
    Bridge.Begin(0x75D21B78);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_TOUCHING_CHAR(In p0, In p1) {
    Bridge.Begin(0x03FB6DED);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_TOUCHING_OBJECT(In p0, In p1) {
    Bridge.Begin(0x3AB06137);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CHAR_TOUCHING_VEHICLE(In p0, In p1) {
    Bridge.Begin(0x307A4B8E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_CONTROL_PRESSED(In p0, In p1) {
    Bridge.Begin(0x0E635761);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_GARAGE_CLOSED(In p0) {
    Bridge.Begin(0x26BC1939);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_GARAGE_OPEN(In p0) {
    Bridge.Begin(0x65A80992);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_GROUP_LEADER(In p0, In p1) {
    Bridge.Begin(0x2CEC22DA);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_GROUP_MEMBER(In p0, In p1) {
    Bridge.Begin(0x674D6F8E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_IN_LAN_MODE() {
    Bridge.Begin(0x1B8E7EED);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_MINIGAME_IN_PROGRESS() {
    Bridge.Begin(0x68F06A02);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_MODEL_IN_CDIMAGE(In p0) {
    Bridge.Begin(0x771C2838);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_NETWORK_PLAYER_ACTIVE(In p0) {
    Bridge.Begin(0x4E237943);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_OBJECT_ATTACHED(In p0) {
    Bridge.Begin(0x701F4004);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_OBJECT_ON_FIRE(In p0) {
    Bridge.Begin(0x7A240412);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PAUSE_MENU_ACTIVE() {
    Bridge.Begin(0x6C4568A7);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PED_ATTACHED_TO_ANY_CAR(In p0) {
    Bridge.Begin(0x78DC034E);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PED_A_MISSION_PED(In p0) {
    Bridge.Begin(0x05801768);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PED_IN_COMBAT(In p0) {
    Bridge.Begin(0x020106D6);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PED_IN_GROUP(In p0) {
    Bridge.Begin(0x365054A7);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PED_RAGDOLL(In p0) {
    Bridge.Begin(0x3E251ADE);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PLAYER_CONTROL_ON(In p0) {
    Bridge.Begin(0x30CD2F1F);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PLAYER_FREE_AIMING_AT_CHAR(In p0, In p1) {
    Bridge.Begin(0x30D427B4);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PLAYER_PLAYING(In p0) {
    Bridge.Begin(0x08274BA4);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PLAYER_PRESSING_HORN(In p0) {
    Bridge.Begin(0x583A7A8B);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_PLAYER_TARGETTING_OBJECT(In p0, In p1) {
    Bridge.Begin(0x679934F9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_POINT_OBSCURED_BY_A_MISSION_ENTITY(In p0, In p1, In p2, In p3, In p4, In p5) {
    Bridge.Begin(0x7FBC713E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_SCRIPTED_SPEECH_PLAYING(In p0) {
    Bridge.Begin(0x12D71B44);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_THIS_MODEL_A_BIKE(In p0) {
    Bridge.Begin(0x57F46B33);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_THIS_MODEL_A_BOAT(In p0) {
    Bridge.Begin(0x43CC0913);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_THIS_MODEL_A_CAR(In p0) {
    Bridge.Begin(0x6EA92FD5);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_THIS_MODEL_A_HELI(In p0) {
    Bridge.Begin(0x62EA75E0);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_THIS_MODEL_A_PED(In p0) {
    Bridge.Begin(0x0E2438E5);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_THIS_MODEL_A_PLANE(In p0) {
    Bridge.Begin(0x176F4D4C);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_THIS_MODEL_A_TRAIN(In p0) {
    Bridge.Begin(0x7B8537F7);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_THIS_MODEL_A_VEHICLE(In p0) {
    Bridge.Begin(0x62BC0AEE);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_VEHICLE_EXTRA_TURNED_ON(In p0, In p1) {
    Bridge.Begin(0x4B920E81);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_VEHICLE_ON_ALL_WHEELS(In p0) {
    Bridge.Begin(0x4D460265);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool IS_VEH_DRIVEABLE(In p0) {
    Bridge.Begin(0x17BC668D);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void LOAD_ALL_OBJECTS_NOW() {
    Bridge.Begin(0x4BF36A32);
    Bridge.Go();
    Bridge.End();
  }
  internal static uint LOAD_ALL_PATH_NODES(In p0) {
    Bridge.Begin(0x356C2DDB);
    Bridge.Value(p0);
    Bridge.Go();
    var r = Bridge.R;
    Bridge.End();
    return r;
  }
  internal static void LOAD_CHAR_DECISION_MAKER<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x7F7B4FC5);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void LOAD_COMBAT_DECISION_MAKER<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x0C7B14D9);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void LOAD_SCENE(In p0, In p1, In p2) {
    Bridge.Begin(0x39F62BFB);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void LOCK_CAR_DOORS(In p0, In p1) {
    Bridge.Begin(0x6702757C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void MARK_CAR_AS_NO_LONGER_NEEDED<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x20C76FD1);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void MARK_CHAR_AS_NO_LONGER_NEEDED<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x0B774604);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void MARK_MODEL_AS_NO_LONGER_NEEDED(In p0) {
    Bridge.Begin(0x00FA0E33);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void MARK_OBJECT_AS_NO_LONGER_NEEDED<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x493B655B);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static int NETWORK_GET_GAME_MODE() {
    Bridge.Begin(0x29A75D1F);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static bool NETWORK_IS_GAME_RANKED() {
    Bridge.Begin(0x50C72493);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static bool NETWORK_IS_SESSION_STARTED() {
    Bridge.Begin(0x65B83AFB);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static int NETWORK_SEND_TEXT_CHAT(In p0, In p1) {
    Bridge.Begin(0x18C67E6D);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static void OPEN_CAR_DOOR(In p0, In p1) {
    Bridge.Begin(0x1E352CEF);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void OPEN_GARAGE(In p0) {
    Bridge.Begin(0x5086785F);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void OPEN_SEQUENCE_TASK<T0>(ref T0 p0) where T0 : unmanaged {
    Bridge.Begin(0x14A67125);
    Bridge.Ref(ref p0);
    Bridge.Go();
    p0 = Bridge.Back<T0>(0);
    Bridge.End();
  }
  internal static void PAUSE_GAME() {
    Bridge.Begin(0x7FB41425);
    Bridge.Go();
    Bridge.End();
  }
  internal static void PLAY_AUDIO_EVENT(In p0) {
    Bridge.Begin(0x486F3D93);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void PLAY_SOUND(In p0, In p1) {
    Bridge.Begin(0x47CA7C53);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void PLAY_SOUND_FRONTEND(In p0, In p1) {
    Bridge.Begin(0x4DAF2C87);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void POINT_CAM_AT_COORD(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x4496175C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void POINT_CAM_AT_OBJECT(In p0, In p1) {
    Bridge.Begin(0x5E627D20);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void POINT_CAM_AT_PED(In p0, In p1) {
    Bridge.Begin(0x495B0B6F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void POINT_CAM_AT_VEHICLE(In p0, In p1) {
    Bridge.Begin(0x69F02BA0);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void POPULATE_NOW() {
    Bridge.Begin(0x7E3A7E2A);
    Bridge.Go();
    Bridge.End();
  }
  internal static void PREVIEW_RINGTONE(In p0) {
    Bridge.Begin(0x79660015);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void PRINT_STRING_WITH_LITERAL_STRING_NOW(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x0CA539D6);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void RELEASE_SOUND_ID(In p0) {
    Bridge.Begin(0x211D390A);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void RELEASE_TIME_OF_DAY() {
    Bridge.Begin(0x2AD2206E);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REMOVE_ALL_CHAR_WEAPONS(In p0) {
    Bridge.Begin(0x6BA520F0);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REMOVE_ANIMS(In p0) {
    Bridge.Begin(0x55E00E7E);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REMOVE_BLIP(In p0) {
    Bridge.Begin(0x7BBF3625);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REMOVE_CHAR_FROM_GROUP(In p0) {
    Bridge.Begin(0x649316B7);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REMOVE_FAKE_NETWORK_NAME_FROM_PED(In p0) {
    Bridge.Begin(0x37A86FBD);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REMOVE_GROUP(In p0) {
    Bridge.Begin(0x250C2D39);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REMOVE_PED_HELMET(In p0, In p1) {
    Bridge.Begin(0x15F033A6);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REMOVE_PICKUP(In p0) {
    Bridge.Begin(0x2119007F);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REMOVE_SCRIPT_FIRE(In p0) {
    Bridge.Begin(0x0E633C13);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REMOVE_WEAPON_FROM_CHAR(In p0, In p1) {
    Bridge.Begin(0x2485231E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REQUEST_ANIMS(In p0) {
    Bridge.Begin(0x65F874DE);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REQUEST_COLLISION_AT_POSN(In p0, In p1, In p2) {
    Bridge.Begin(0x12ED0BC9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REQUEST_COLLISION_FOR_MODEL(In p0) {
    Bridge.Begin(0x66E93537);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void REQUEST_MODEL(In p0) {
    Bridge.Begin(0x502B5185);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void RETUNE_RADIO_TO_STATION_INDEX(In p0) {
    Bridge.Begin(0x48ED6432);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SAY_AMBIENT_SPEECH(In p0, In p1, In p2, In p3, In p4) {
    Bridge.Begin(0x5CF149C8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SEND_NM_MESSAGE(In p0) {
    Bridge.Begin(0x75AC2519);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_AMBIENT_VOICE_NAME(In p0, In p1) {
    Bridge.Begin(0x426A4ED8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static int SET_AMMO_IN_CLIP(In p0, In p1, In p2) {
    Bridge.Begin(0x6E1A0A84);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static void SET_BLIP_AS_FRIENDLY(In p0, In p1) {
    Bridge.Begin(0x0580462A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_BLIP_AS_SHORT_RANGE(In p0, In p1) {
    Bridge.Begin(0x2ED90276);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(In p0, In p1) {
    Bridge.Begin(0x76247429);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAM_ACTIVE(In p0, In p1) {
    Bridge.Begin(0x43E42686);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAM_FOV(In p0, In p1) {
    Bridge.Begin(0x55D470C2);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAM_POS(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x152F6314);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAM_PROPAGATE(In p0, In p1) {
    Bridge.Begin(0x44414E60);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAM_ROT(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x746744D1);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAM_TARGET_PED(In p0, In p1) {
    Bridge.Begin(0x50E21E4C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAN_BURST_CAR_TYRES(In p0, In p1) {
    Bridge.Begin(0x24DE2039);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAR_AS_MISSION_CAR(In p0) {
    Bridge.Begin(0x210A33B2);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAR_CAN_BE_DAMAGED(In p0, In p1) {
    Bridge.Begin(0x394E733E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAR_CAN_BE_VISIBLY_DAMAGED(In p0, In p1) {
    Bridge.Begin(0x4727446B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAR_COORDINATES(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x567B6C56);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAR_DENSITY_MULTIPLIER(In p0) {
    Bridge.Begin(0x0AA73A12);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAR_ENGINE_ON(In p0, In p1, In p2) {
    Bridge.Begin(0x0CAA42D0);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAR_FORWARD_SPEED(In p0, In p1) {
    Bridge.Begin(0x65BB0060);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAR_HEADING(In p0, In p1) {
    Bridge.Begin(0x75E40528);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAR_HEALTH(In p0, In p1) {
    Bridge.Begin(0x49B6525C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static int SET_CAR_ON_GROUND_PROPERLY(In p0) {
    Bridge.Begin(0x0E717E98);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static void SET_CAR_PROOFS(In p0, In p1, In p2, In p3, In p4, In p5) {
    Bridge.Begin(0x137C35BA);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CAR_VISIBLE(In p0, In p1) {
    Bridge.Begin(0x02D13D06);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_ACCURACY(In p0, In p1) {
    Bridge.Begin(0x1958471A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_AMMO(In p0, In p1, In p2) {
    Bridge.Begin(0x437D247E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_AS_ENEMY(In p0, In p1) {
    Bridge.Begin(0x1C35407F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_AS_MISSION_CHAR(In p0) {
    Bridge.Begin(0x60EC0540);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_CANT_BE_DRAGGED_OUT(In p0, In p1) {
    Bridge.Begin(0x2E5C36C0);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_CAN_BE_KNOCKED_OFF_BIKE(In p0, In p1) {
    Bridge.Begin(0x30C54CD2);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_COMPONENT_VARIATION(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x71A52973);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_COORDINATES(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x689D0F5F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_DECISION_MAKER(In p0, In p1) {
    Bridge.Begin(0x01F8116C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_FIRE_DAMAGE_MULTIPLIER(In p0, In p1) {
    Bridge.Begin(0x29AE70A8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_GRAVITY(In p0, In p1) {
    Bridge.Begin(0x602C46E7);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_HEADING(In p0, In p1) {
    Bridge.Begin(0x46B5523B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_HEALTH(In p0, In p1) {
    Bridge.Begin(0x575E2880);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_INVINCIBLE(In p0, In p1) {
    Bridge.Begin(0x2A58578B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_IS_TARGET_PRIORITY(In p0, In p1) {
    Bridge.Begin(0x163A1D77);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_KEEP_TASK(In p0, In p1) {
    Bridge.Begin(0x264009D3);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_MAX_HEALTH(In p0, In p1) {
    Bridge.Begin(0x08A453C9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_MONEY(In p0, In p1) {
    Bridge.Begin(0x7B44224F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_NEVER_LEAVES_GROUP(In p0, In p1) {
    Bridge.Begin(0x0F4C513E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_NOT_DAMAGED_BY_RELATIONSHIP_GROUP(In p0, In p1, In p2) {
    Bridge.Begin(0x077A0221);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_PROOFS(In p0, In p1, In p2, In p3, In p4, In p5) {
    Bridge.Begin(0x76F25B4B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_PROP_INDEX(In p0, In p1, In p2) {
    Bridge.Begin(0x5FE95249);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_RANDOM_COMPONENT_VARIATION(In p0) {
    Bridge.Begin(0x47D9437C);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_RELATIONSHIP(In p0, In p1, In p2) {
    Bridge.Begin(0x6D9538E1);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_RELATIONSHIP_GROUP(In p0, In p1) {
    Bridge.Begin(0x61822A3C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_SPHERE_DEFENSIVE_AREA(In p0, In p1, In p2, In p3, In p4) {
    Bridge.Begin(0x56AD2409);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_VELOCITY(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x07C76803);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_VISIBLE(In p0, In p1) {
    Bridge.Begin(0x04CF0105);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_WANTED_BY_POLICE(In p0, In p1) {
    Bridge.Begin(0x05C619D7);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_WILL_COWER_INSTEAD_OF_FLEEING(In p0, In p1) {
    Bridge.Begin(0x58FB0BC1);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_WILL_DO_DRIVEBYS(In p0, In p1) {
    Bridge.Begin(0x2C9E0483);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_WILL_FLY_THROUGH_WINDSCREEN(In p0, In p1) {
    Bridge.Begin(0x6FC75ABD);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_WILL_MOVE_WHEN_INJURED(In p0, In p1) {
    Bridge.Begin(0x1EF36397);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CHAR_WILL_USE_CARS_IN_COMBAT(In p0, In p1) {
    Bridge.Begin(0x2FD83FB5);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_COMBAT_DECISION_MAKER(In p0, In p1) {
    Bridge.Begin(0x526B048C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_CURRENT_CHAR_WEAPON(In p0, In p1, In p2) {
    Bridge.Begin(0x6CF44DD6);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_CAN_CHANGE_TARGET(In p0, In p1) {
    Bridge.Begin(0x51F54148);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_CAUTION(In p0, In p1) {
    Bridge.Begin(0x6BAC2781);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_FIRE_RATE(In p0, In p1) {
    Bridge.Begin(0x31FC3392);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_LOW_HEALTH(In p0, In p1) {
    Bridge.Begin(0x2FFA6C89);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_MOVEMENT_STYLE(In p0, In p1) {
    Bridge.Begin(0x0273134E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_NAVIGATION_STYLE(In p0, In p1) {
    Bridge.Begin(0x26A1722C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_RETREATING_BEHAVIOUR(In p0, In p1) {
    Bridge.Begin(0x67890049);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_SIGHT_RANGE(In p0, In p1) {
    Bridge.Begin(0x2F444F95);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_STANDING_STYLE(In p0, In p1) {
    Bridge.Begin(0x7D767108);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_TARGET_INJURED_REACTION(In p0, In p1) {
    Bridge.Begin(0x7CAE2557);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_TARGET_LOSS_RESPONSE(In p0, In p1) {
    Bridge.Begin(0x65490A3D);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_TEAMWORK(In p0, In p1) {
    Bridge.Begin(0x7EAE7F2F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DECISION_MAKER_ATTRIBUTE_WEAPON_ACCURACY(In p0, In p1) {
    Bridge.Begin(0x21B8337F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DRAW_PLAYER_COMPONENT(In p0, In p1) {
    Bridge.Begin(0x3EFE3DC8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_DRUNK_CAM(In p0, In p1, In p2) {
    Bridge.Begin(0x74B90C48);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_ENGINE_HEALTH(In p0, In p1) {
    Bridge.Begin(0x3F413561);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_EVERYONE_IGNORE_PLAYER(In p0, In p1) {
    Bridge.Begin(0x059901B9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_EXTRA_CAR_COLOURS(In p0, In p1, In p2) {
    Bridge.Begin(0x6CB14354);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_FLOAT_STAT(In p0, In p1) {
    Bridge.Begin(0x5213511B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GARAGE_LEAVE_CAMERA_ALONE(In p0, In p1) {
    Bridge.Begin(0x5BC10979);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GRAVITY_OFF(In p0) {
    Bridge.Begin(0x3CDA1A07);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GROUP_CHAR_DECISION_MAKER(In p0, In p1) {
    Bridge.Begin(0x14166075);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GROUP_CHAR_DUCKS_WHEN_AIMED_AT(In p0, In p1) {
    Bridge.Begin(0x5C8C7F9E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GROUP_COMBAT_DECISION_MAKER(In p0, In p1) {
    Bridge.Begin(0x58123F7A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GROUP_FOLLOW_STATUS(In p0, In p1) {
    Bridge.Begin(0x64B9757E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GROUP_FORMATION(In p0, In p1) {
    Bridge.Begin(0x6D05484F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GROUP_FORMATION_SPACING(In p0, In p1) {
    Bridge.Begin(0x69315157);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GROUP_LEADER(In p0, In p1) {
    Bridge.Begin(0x04C85E23);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GROUP_MEMBER(In p0, In p1) {
    Bridge.Begin(0x5E0F611E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_GROUP_SEPARATION_RANGE(In p0, In p1) {
    Bridge.Begin(0x22DD329E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_HAS_BEEN_OWNED_BY_PLAYER(In p0, In p1) {
    Bridge.Begin(0x25750E4F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_INT_STAT(In p0, In p1) {
    Bridge.Begin(0x1B64665B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_MINIGAME_IN_PROGRESS(In p0) {
    Bridge.Begin(0x3ED135AD);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_NEEDS_TO_BE_HOTWIRED(In p0, In p1) {
    Bridge.Begin(0x40A708A6);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_NM_MESSAGE_BOOL(In p0, In p1) {
    Bridge.Begin(0x202F384E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_NM_MESSAGE_FLOAT(In p0, In p1) {
    Bridge.Begin(0x6CE00370);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_NM_MESSAGE_INSTANCE_INDEX(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x48543AED);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_NM_MESSAGE_INT(In p0, In p1) {
    Bridge.Begin(0x49105005);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_NM_MESSAGE_STRING(In p0, In p1) {
    Bridge.Begin(0x3F296F78);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_NM_MESSAGE_VEC3(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x6E8F7FA4);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_OBJECT_COLLISION(In p0, In p1) {
    Bridge.Begin(0x24A40229);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_OBJECT_COORDINATES(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x52FD30EB);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_OBJECT_DYNAMIC(In p0, In p1) {
    Bridge.Begin(0x2C591CCD);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_OBJECT_HEADING(In p0, In p1) {
    Bridge.Begin(0x4F5D027C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_OBJECT_QUATERNION(In p0, In p1, In p2, In p3, In p4) {
    Bridge.Begin(0x71270D73);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_OBJECT_RECORDS_COLLISIONS(In p0, In p1) {
    Bridge.Begin(0x0CA93513);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_OBJECT_ROTATION(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x081D549C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_OBJECT_VISIBLE(In p0, In p1) {
    Bridge.Begin(0x372C7B2A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PED_DENSITY_MULTIPLIER(In p0) {
    Bridge.Begin(0x540F2DF7);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PED_DIES_WHEN_INJURED(In p0, In p1) {
    Bridge.Begin(0x3BF93ED7);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PED_PATH_MAY_DROP_FROM_HEIGHT(In p0, In p1) {
    Bridge.Begin(0x4F37648C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PED_PATH_MAY_USE_CLIMBOVERS(In p0, In p1) {
    Bridge.Begin(0x34BD72D7);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PED_PATH_MAY_USE_LADDERS(In p0, In p1) {
    Bridge.Begin(0x6B2838C7);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PETROL_TANK_HEALTH(In p0, In p1) {
    Bridge.Begin(0x17E2319C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PICKUP_COLLECTABLE_BY_CAR(In p0, In p1) {
    Bridge.Begin(0x6DA91393);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PLAYERSETTINGS_MODEL_VARIATIONS_CHOICE(In p0) {
    Bridge.Begin(0x27650F37);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PLAYER_CONTROL(In p0, In p1) {
    Bridge.Begin(0x1A6203EA);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PLAYER_NEVER_GETS_TIRED(In p0, In p1) {
    Bridge.Begin(0x0DDC19F4);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_PLAYER_TEAM(In p0, In p1) {
    Bridge.Begin(0x3E733990);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_RADAR_ZOOM(In p0) {
    Bridge.Begin(0x35E37826);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_RELATIONSHIP(In p0, In p1, In p2) {
    Bridge.Begin(0x03D916E4);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_ROOM_FOR_CAR_BY_KEY(In p0, In p1) {
    Bridge.Begin(0x1E106A88);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_ROOM_FOR_CHAR_BY_KEY(In p0, In p1) {
    Bridge.Begin(0x620C26D8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_ROUTE(In p0, In p1) {
    Bridge.Begin(0x7B8D68E7);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_SENSE_RANGE(In p0, In p1) {
    Bridge.Begin(0x44D56F66);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_SIREN_WITH_NO_DRIVER(In p0, In p1) {
    Bridge.Begin(0x47FD2517);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_STATE_OF_CLOSEST_DOOR_OF_TYPE(In p0, In p1, In p2, In p3, In p4, In p5) {
    Bridge.Begin(0x10974B70);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_TIME_OF_DAY(In p0, In p1) {
    Bridge.Begin(0x52100540);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_TIME_ONE_DAY_BACK() {
    Bridge.Begin(0x18136217);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_TIME_ONE_DAY_FORWARD() {
    Bridge.Begin(0x79CF27AC);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_TIME_SCALE(In p0) {
    Bridge.Begin(0x24D467CC);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_TRAIN_CRUISE_SPEED(In p0, In p1) {
    Bridge.Begin(0x02E93A3E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_TRAIN_SPEED(In p0, In p1) {
    Bridge.Begin(0x3F4950AC);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_VARIABLE_ON_SOUND(In p0, In p1, In p2) {
    Bridge.Begin(0x39200B83);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_VEHICLE_DIRT_LEVEL(In p0, In p1) {
    Bridge.Begin(0x02A57428);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_VEHICLE_QUATERNION(In p0, In p1, In p2, In p3, In p4) {
    Bridge.Begin(0x43573596);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_VEH_HAZARDLIGHTS(In p0, In p1) {
    Bridge.Begin(0x24B42ED2);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_VEH_INTERIORLIGHT(In p0, In p1) {
    Bridge.Begin(0x49EA22C8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_VOICE_ID_FROM_HEAD_COMPONENT(In p0, In p1, In p2) {
    Bridge.Begin(0x02794E6B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SET_WANTED_MULTIPLIER(In p0) {
    Bridge.Begin(0x51E14C1B);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SHUT_CAR_DOOR(In p0, In p1) {
    Bridge.Begin(0x5E7A620E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SOUND_CAR_HORN(In p0, In p1) {
    Bridge.Begin(0x024859B5);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static int START_CAR_FIRE(In p0) {
    Bridge.Begin(0x3D703ED7);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static int START_CHAR_FIRE(In p0) {
    Bridge.Begin(0x5FB31295);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static void START_END_CREDITS_MUSIC() {
    Bridge.Begin(0x587E55D3);
    Bridge.Go();
    Bridge.End();
  }
  internal static int START_OBJECT_FIRE(In p0) {
    Bridge.Begin(0x2D7D5DD2);
    Bridge.Value(p0);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static int START_SCRIPT_FIRE(In p0, In p1, In p2, In p3, In p4) {
    Bridge.Begin(0x24742BB9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Go();
    var r = unchecked((int)Bridge.R);
    Bridge.End();
    return r;
  }
  internal static void STOP_END_CREDITS_MUSIC() {
    Bridge.Begin(0x47E93CB8);
    Bridge.Go();
    Bridge.End();
  }
  internal static void STOP_PREVIEW_RINGTONE() {
    Bridge.Begin(0x5B1D57EF);
    Bridge.Go();
    Bridge.End();
  }
  internal static void STORE_SCORE<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x1E203014);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void STORE_WANTED_LEVEL<T1>(In p0, ref T1 p1) where T1 : unmanaged {
    Bridge.Begin(0x12AA6D71);
    Bridge.Value(p0);
    Bridge.Ref(ref p1);
    Bridge.Go();
    p1 = Bridge.Back<T1>(1);
    Bridge.End();
  }
  internal static void SWITCH_CAR_SIREN(In p0, In p1) {
    Bridge.Begin(0x7781290F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SWITCH_MAD_DRIVERS(In p0) {
    Bridge.Begin(0x34CB6291);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void SWITCH_PED_TO_ANIMATED(In p0, In p1) {
    Bridge.Begin(0x762301C8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static bool SWITCH_PED_TO_RAGDOLL(In p0, In p1, In p2, In p3, In p4, In p5, In p6) {
    Bridge.Begin(0x1A0F56C5);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Go();
    var r = Bridge.RB;
    Bridge.End();
    return r;
  }
  internal static void TURN_OFF_VEHICLE_EXTRA(In p0, In p1, In p2) {
    Bridge.Begin(0x05966824);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void UNLOCK_RAGDOLL(In p0, In p1) {
    Bridge.Begin(0x2F2F51E9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void UNPAUSE_GAME() {
    Bridge.Begin(0x2A783A43);
    Bridge.Go();
    Bridge.End();
  }
  internal static void WARP_CHAR_FROM_CAR_TO_CAR(In p0, In p1, In p2) {
    Bridge.Begin(0x3AE77439);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void WARP_CHAR_INTO_CAR(In p0, In p1) {
    Bridge.Begin(0x73D3504A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void WARP_CHAR_INTO_CAR_AS_PASSENGER(In p0, In p1, In p2) {
    Bridge.Begin(0x172376FE);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void WASH_VEHICLE_TEXTURES(In p0, In p1) {
    Bridge.Begin(0x69491CFA);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_AIM_GUN_AT_CHAR(In p0, In p1, In p2) {
    Bridge.Begin(0x4437501B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_AIM_GUN_AT_COORD(In p0, In p1, In p2, In p3, In p4) {
    Bridge.Begin(0x0AA202B0);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_CAR_DRIVE_WANDER(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x1E9635A9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_CAR_MISSION(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7) {
    Bridge.Begin(0x36273536);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_CAR_MISSION_COORS_TARGET(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8, In p9) {
    Bridge.Begin(0x36D51DDF);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Value(p9);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_CAR_MISSION_COORS_TARGET_NOT_AGAINST_TRAFFIC(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8, In p9) {
    Bridge.Begin(0x3CB4693B);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Value(p9);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_CAR_MISSION_NOT_AGAINST_TRAFFIC(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7) {
    Bridge.Begin(0x3BE7444A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_CAR_MISSION_PED_TARGET(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7) {
    Bridge.Begin(0x39C2663E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_CAR_MISSION_PED_TARGET_NOT_AGAINST_TRAFFIC(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7) {
    Bridge.Begin(0x178332FF);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_COMBAT(In p0, In p1) {
    Bridge.Begin(0x1F157FD3);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_COMBAT_HATED_TARGETS_AROUND_CHAR(In p0, In p1) {
    Bridge.Begin(0x127669D3);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_COMBAT_HATED_TARGETS_AROUND_CHAR_TIMED(In p0, In p1, In p2) {
    Bridge.Begin(0x15012850);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_COMBAT_TIMED(In p0, In p1, In p2) {
    Bridge.Begin(0x56F04A05);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_DIE(In p0) {
    Bridge.Begin(0x7EED364B);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_DRIVE_POINT_ROUTE(In p0, In p1, In p2) {
    Bridge.Begin(0x2C18736E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_ENTER_CAR_AS_DRIVER(In p0, In p1, In p2) {
    Bridge.Begin(0x5BF03315);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_ENTER_CAR_AS_PASSENGER(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x0A2C70AF);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_EVERYONE_LEAVE_CAR(In p0) {
    Bridge.Begin(0x41E45BE5);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_EXTEND_ROUTE(In p0, In p1, In p2) {
    Bridge.Begin(0x75353EA4);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_FLUSH_ROUTE() {
    Bridge.Begin(0x760E0A0F);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_FOLLOW_NAV_MESH_TO_COORD(In p0, In p1, In p2, In p3, In p4, In p5, In p6) {
    Bridge.Begin(0x1B31390E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_GOTO_CHAR_OFFSET(In p0, In p1, In p2, In p3, In p4) {
    Bridge.Begin(0x658028BA);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_GO_STRAIGHT_TO_COORD(In p0, In p1, In p2, In p3, In p4, In p5) {
    Bridge.Begin(0x19591255);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_GUARD_CURRENT_POSITION(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x3E6137CB);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_HANDS_UP(In p0, In p1) {
    Bridge.Begin(0x68232D31);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_HELI_MISSION(In p0, In p1, In p2, In p3, In p4, In p5, In p6, In p7, In p8, In p9, In p10, In p11, In p12) {
    Bridge.Begin(0x0F227D5A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Value(p6);
    Bridge.Value(p7);
    Bridge.Value(p8);
    Bridge.Value(p9);
    Bridge.Value(p10);
    Bridge.Value(p11);
    Bridge.Value(p12);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_LEAVE_ANY_CAR(In p0) {
    Bridge.Begin(0x1114089D);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_LEAVE_CAR(In p0, In p1) {
    Bridge.Begin(0x6B85214E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_LEAVE_CAR_DONT_CLOSE_DOOR(In p0, In p1) {
    Bridge.Begin(0x1C9A376D);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_LEAVE_CAR_IMMEDIATELY(In p0, In p1) {
    Bridge.Begin(0x7BFB484F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_LOOK_AT_CHAR(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x2DD35B3F);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_LOOK_AT_COORD(In p0, In p1, In p2, In p3, In p4, In p5) {
    Bridge.Begin(0x26E27605);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_LOOK_AT_OBJECT(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x27C740D0);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_LOOK_AT_VEHICLE(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x4A2C5544);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_PAUSE(In p0, In p1) {
    Bridge.Begin(0x5E702E2C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_PERFORM_SEQUENCE(In p0, In p1) {
    Bridge.Begin(0x36A33C21);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_PLAY_ANIM_WITH_FLAGS(In p0, In p1, In p2, In p3, In p4, In p5) {
    Bridge.Begin(0x75533E74);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_SHOOT_AT_CHAR(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x08022967);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_SMART_FLEE_CHAR(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x1880639C);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_SMART_FLEE_CHAR_PREFERRING_PAVEMENTS(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x57AC66E9);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_STAND_STILL(In p0, In p1) {
    Bridge.Begin(0x524C4CB5);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_START_SCENARIO_AT_POSITION(In p0, In p1, In p2, In p3, In p4, In p5) {
    Bridge.Begin(0x0F296C2E);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Value(p4);
    Bridge.Value(p5);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_SWAP_WEAPON(In p0, In p1) {
    Bridge.Begin(0x72AE63C8);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_TURN_CHAR_TO_FACE_CHAR(In p0, In p1) {
    Bridge.Begin(0x0A462B7A);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_TURN_CHAR_TO_FACE_COORD(In p0, In p1, In p2, In p3) {
    Bridge.Begin(0x51517B11);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Value(p3);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_USE_MOBILE_PHONE(In p0, In p1) {
    Bridge.Begin(0x417F6EBD);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_USE_MOBILE_PHONE_TIMED(In p0, In p1) {
    Bridge.Begin(0x0BAD1A62);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_WANDER_STANDARD(In p0) {
    Bridge.Begin(0x43F5151F);
    Bridge.Value(p0);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_WARP_CHAR_INTO_CAR_AS_DRIVER(In p0, In p1) {
    Bridge.Begin(0x6F363A21);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Go();
    Bridge.End();
  }
  internal static void _TASK_WARP_CHAR_INTO_CAR_AS_PASSENGER(In p0, In p1, In p2) {
    Bridge.Begin(0x06B30CBF);
    Bridge.Value(p0);
    Bridge.Value(p1);
    Bridge.Value(p2);
    Bridge.Go();
    Bridge.End();
  }
}

}  // namespace GTA
