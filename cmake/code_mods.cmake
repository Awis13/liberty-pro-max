# The game folder's code mods, which tools/lift.sh prepares into
# generated/mods (only when there are some) and lifts with GTAIV.exe.
#
# gtaiv_code_mods(<target> <source> <mods_dir> <mac_app>)
#   target    the game's executable
#   source    src/code_mods.cpp: compiled with GTAIV_CODE_MODS, which builds
#             the list (mods_dir/lifted_dlls.inc) into it, when
#             mods_dir/manifest.json lists modules
#   mods_dir  generated/mods
#   mac_app   the Mac's app bundle
# The prepared files (manifest.json's `file`s) are copied after the target
# is built, in their folders, into the folder main.cpp points the runtime at
# (code_mods::Folder): `mods` in the target's folder, which is the app's own
# folder on iPad, iPhone and Apple TV (their bundle is flat; tools/ios_bundle.sh
# copies it whole), and on the Mac also into mac_app's Contents/Resources/mods.
# Built without any, those folders are removed. Called before the Mac's app is
# signed, as its commands run in the order they were added.
function(gtaiv_code_mods target source mods_dir mac_app)
  # Read when CMake configures, and again when the manifest changes: the
  # GLOB with CONFIGURE_DEPENDS notices it appear or go (tools/lift.sh
  # removes generated/mods without mods), CMAKE_CONFIGURE_DEPENDS notices a
  # new one written over it.
  file(GLOB manifest CONFIGURE_DEPENDS "${mods_dir}/manifest.json")
  set(files "")
  if(manifest)
    set_property(DIRECTORY APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${manifest}")
    file(READ "${manifest}" json)
    string(JSON count LENGTH "${json}" modules)
    if(count GREATER 0)
      math(EXPR last "${count} - 1")
      foreach(i RANGE ${last})
        string(JSON f GET "${json}" modules ${i} file)
        list(APPEND files "${f}")
      endforeach()
    endif()
  endif()
  set(dests "$<TARGET_FILE_DIR:${target}>/mods")
  if(APPLE AND NOT CMAKE_SYSTEM_NAME MATCHES "^(iOS|tvOS)$")
    list(APPEND dests "${mac_app}/Contents/Resources/mods")
  endif()
  set(copy "")
  foreach(d IN LISTS dests)
    list(APPEND copy COMMAND ${CMAKE_COMMAND} -E rm -rf "${d}")
    foreach(f IN LISTS files)
      get_filename_component(sub "${f}" DIRECTORY)
      list(APPEND copy COMMAND ${CMAKE_COMMAND} -E make_directory "${d}/${sub}"
                       COMMAND ${CMAKE_COMMAND} -E copy "${mods_dir}/${f}" "${d}/${f}")
    endforeach()
  endforeach()
  if(files)
    set_property(SOURCE "${source}" APPEND PROPERTY COMPILE_DEFINITIONS GTAIV_CODE_MODS)
  endif()
  add_custom_command(TARGET ${target} POST_BUILD ${copy} VERBATIM)
endfunction()
