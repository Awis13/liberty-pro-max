// now_playing_title (src/now_playing_title.h): the artist and song out of
// ZiT's line in each language of the game. The lines are the games' own
// (TM_82_ labels); the Russian one is in the game's bytes for Cyrillic.

#include "now_playing_title.h"

#include <cstdio>
#include <string>

namespace {

int g_failures = 0;

void ExpectTitle(const std::string& zit, const std::string& want, int line) {
  const std::string got = now_playing::Title(zit);
  if (got == want) return;
  std::fprintf(stderr, "now_playing_title_test.cpp:%d: FAILED: \"%s\" gave \"%s\", want \"%s\"\n", line,
               zit.c_str(), got.c_str(), want.c_str());
  g_failures++;
}
#define EXPECT_TITLE(zit, want) ExpectTitle((zit), (want), __LINE__)

void TestLanguages() {
  EXPECT_TITLE("ZiT! Spotted RUSLANA: Wild Dances", "RUSLANA: Wild Dances");
  EXPECT_TITLE("ZiT! Repérage de RUSLANA: Wild Dances", "RUSLANA: Wild Dances");
  EXPECT_TITLE("ZiT! Erkannt: RUSLANA: Wild Dances", "RUSLANA: Wild Dances");
  EXPECT_TITLE("ZiT! Trovata RUSLANA: Wild Dances", "RUSLANA: Wild Dances");
  EXPECT_TITLE("ZiT! ha identificado: RUSLANA: Wild Dances", "RUSLANA: Wild Dances");
  EXPECT_TITLE("ZiT! \xBC\xBD\xBC\xB5\xBB\xAE\xB9\xAE \xCB\xC0\xC1 \xB8\xBC\xBA\xBD\xBC\xB5\xB6\xC4\xB6\xCC - PAPOOSE: Stylin'",
               "PAPOOSE: Stylin'");
}

void TestArtists() {
  // Several words, a hyphen, an apostrophe in the song.
  EXPECT_TITLE("ZiT! Spotted THE PRAIRIE CARTEL: Homicide", "THE PRAIRIE CARTEL: Homicide");
  EXPECT_TITLE("ZiT! Repérage de GIL SCOTT-HERON: Home Is Where The Hatred Is",
               "GIL SCOTT-HERON: Home Is Where The Hatred Is");
  EXPECT_TITLE("ZiT! ha identificado: CRO-MAGS: It's The Limit", "CRO-MAGS: It's The Limit");
}

void TestNotZit() {
  EXPECT_TITLE("", "");
  EXPECT_TITLE("Spotted RUSLANA: Wild Dances", "");
  EXPECT_TITLE("ZiT!", "");
  EXPECT_TITLE("ZiT! Spotted", "");
  EXPECT_TITLE("ZiT! nothing here", "");
}

}  // namespace

int main() {
  TestLanguages();
  TestArtists();
  TestNotZit();
  if (g_failures) {
    std::fprintf(stderr, "now_playing_title_test: %d failed\n", g_failures);
    return 1;
  }
  std::printf("now_playing_title_test: all passed\n");
  return 0;
}
