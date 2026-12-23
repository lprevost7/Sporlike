shader_type spatial;
render_mode blend_add,unshaded,cull_front,depth_draw_never,fog_disabled;
uniform vec4 tint : source_color = vec4(.35,.65,1.,1.);
uniform float power = 1.;
void fragment(){ float f=clamp(dot(-NORMAL,VIEW),0.,1.); ALBEDO=tint.rgb*pow(f,3.2)*power*1.6; }
