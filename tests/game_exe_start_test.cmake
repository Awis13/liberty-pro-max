# The game's start (src/main.cpp) with a folder it cannot start from: it
# says why (of another GTAIV.exe, which file) and exits with 2 before
# anything of the game is loaded.
#   cmake -DGTAIV=<the gtaiv executable> -DWORK=<a folder to make> -P game_exe_start_test.cmake
if(NOT GTAIV OR NOT WORK)
  message(FATAL_ERROR "usage: cmake -DGTAIV=... -DWORK=... -P game_exe_start_test.cmake")
endif()
set(kNotFound "GTAIV.exe not found")
set(kUnsupported "is not Rockstar's GTAIV.exe 1.0.8.0")

file(REMOVE_RECURSE "${WORK}")
file(MAKE_DIRECTORY "${WORK}/empty" "${WORK}/other")
file(WRITE "${WORK}/other/GTAIV.exe" "not the game")
# The game's log is its stderr unless a launcher moved it.
unset(ENV{GTAIV_LOG})

# Starts the game on `folder`: it must exit with 2 saying `line`, not `other`.
function(expect_refused folder line other)
  execute_process(COMMAND "${GTAIV}" --no-launcher --game-dir "${WORK}/${folder}"
    RESULT_VARIABLE code OUTPUT_VARIABLE out ERROR_VARIABLE err TIMEOUT 30)
  if(NOT code STREQUAL "2")
    message(FATAL_ERROR "${folder}: exit ${code}, expected 2\n${err}")
  endif()
  string(FIND "${err}" "${line}" at)
  if(at EQUAL -1)
    message(FATAL_ERROR "${folder}: expected \"${line}\" in:\n${err}")
  endif()
  string(FIND "${err}" "${other}" at)
  if(NOT at EQUAL -1)
    message(FATAL_ERROR "${folder}: unexpected \"${other}\" in:\n${err}")
  endif()
endfunction()

expect_refused(empty "${kNotFound}" "${kUnsupported}")
# The file it names is the one made above, by the path the game was given.
expect_refused(other "gtaiv: ${WORK}/other/GTAIV.exe ${kUnsupported}" "${kNotFound}")
file(REMOVE_RECURSE "${WORK}")
message(STATUS "game_exe_start_test: ok")
