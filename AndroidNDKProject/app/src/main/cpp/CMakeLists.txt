cmake_minimum_required(VERSION 3.22.1)
project(RedQueenNDKGame LANGUAGES C CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

# Force export ANativeActivity_onCreate from static android_native_app_glue
set(CMAKE_SHARED_LINKER_FLAGS "${CMAKE_SHARED_LINKER_FLAGS} -u ANativeActivity_onCreate -Wl,-z,max-page-size=16384")

add_library(native_app_glue STATIC
    ${ANDROID_NDK}/sources/android/native_app_glue/android_native_app_glue.c
)
target_include_directories(native_app_glue PUBLIC
    ${ANDROID_NDK}/sources/android/native_app_glue
)

add_library(RedQueenNDKGame SHARED
    core/redqueen_neural.cpp
    core/compounding_physics.cpp
    core/sintya_ai_core.cpp
    core/locomotion_physics.cpp
    core/horror_director.cpp
    engine/asset_loader.cpp
    engine/world_lab.cpp
    engine/renderer_gles3.cpp
    engine/audio_opensl.cpp
    game/game_session.cpp
    android/android_main.cpp
)

target_include_directories(RedQueenNDKGame PRIVATE
    ${CMAKE_CURRENT_SOURCE_DIR}
    ${CMAKE_CURRENT_SOURCE_DIR}/core
    ${CMAKE_CURRENT_SOURCE_DIR}/engine
    ${CMAKE_CURRENT_SOURCE_DIR}/game
    ${CMAKE_CURRENT_SOURCE_DIR}/third_party
    ${ANDROID_NDK}/sources/android/native_app_glue
)

target_compile_options(RedQueenNDKGame PRIVATE -Wall -Wextra -O2)

target_link_libraries(RedQueenNDKGame
    native_app_glue
    android
    EGL
    GLESv3
    OpenSLES
    log
    m
)
