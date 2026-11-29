//////////////////////////////////////////
//
// NOTE: This is *not* a valid shader file
//
///////////////////////////////////////////
Shader "Rhaon/Particles/Distortion" {
Properties {
_MainTex ("HighLight", 2D) = "white" { }
_ColorTex ("Coloring", 2D) = "white" { }
_BumpTex ("Normal Map", 2D) = "bump" { }
_BumpAmt ("Distortion", Float) = 1
_FlowSpd ("Flow Speed", Vector) = (0,0,0,0)
}
SubShader {
 Tags { "IGNOREPROJECTOR" = "true" "QUEUE" = "AlphaTest+41" "RenderType" = "Opaque" }
 GrabPass {
}
 Pass {
  Tags { "IGNOREPROJECTOR" = "true" "QUEUE" = "AlphaTest+41" "RenderType" = "Opaque" }
  ZWrite Off
  GpuProgramID 23463
}
}
CustomEditor "DistortionMaterial"
}