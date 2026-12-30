cmake_minimum_required(VERSION 3.15)
project(openriglogic_c LANGUAGES C CXX)
# Builds against the OpenRigLogic sources in this repository.
set(READ_ONLY_SOURCE_TREE ON CACHE BOOL "" FORCE)
set(BUILD_SHARED_LIBS OFF)
set(RL_BUILD_PIC ON CACHE BOOL "" FORCE)
add_subdirectory(${CMAKE_CURRENT_SOURCE_DIR}/../.. riglogic EXCLUDE_FROM_ALL)

add_library(openriglogic_c SHARED orl_c.cpp)
set_target_properties(openriglogic_c PROPERTIES CXX_STANDARD 11 CXX_VISIBILITY_PRESET hidden)
target_link_libraries(openriglogic_c PRIVATE RigLogic::riglogic4)

add_executable(make_test_dna EXCLUDE_FROM_ALL make_test_dna.cpp)
set_target_properties(make_test_dna PROPERTIES CXX_STANDARD 11)
target_link_libraries(make_test_dna PRIVATE RigLogic::riglogic4)
