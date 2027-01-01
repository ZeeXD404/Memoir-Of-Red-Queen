cmake_minimum_required(VERSION 3.16)
project(RedQueenNativeCore LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

add_library(RedQueenCore SHARED
    src/redqueen_neural.cpp
    src/compounding_physics.cpp
    src/sintya_ai_core.cpp
    src/locomotion_physics.cpp
    src/horror_director.cpp
)

target_include_directories(RedQueenCore PUBLIC include)

if(MSVC)
    target_compile_options(RedQueenCore PRIVATE /W4 /WX /O2)
else()
    target_compile_options(RedQueenCore PRIVATE -Wall -Wextra -Werror -O2 -fPIC)
endif()

add_executable(rq_lab_tests tests/lab_verification_suite.cpp)
target_link_libraries(rq_lab_tests PRIVATE RedQueenCore)
