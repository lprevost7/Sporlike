shader_type spatial;
render_mode blend_add,unshaded,cull_disabled,depth_draw_never,shadows_disabled;
// Colonnes de lumière, faisceaux et traînées. UV.x descend le long de la forme.
uniform vec4 tint : source_color = vec4(.5,1.,.8,1.);
uniform float power = 1.; uniform float beam = 0.;
void fragment(){
	float f=pow(clamp(abs(dot(NORMAL,VIEW)),0.,1.),1.6);
	float a=mix(1.,1.-UV.x,step(.5,beam));
	ALBEDO=tint.rgb*f*a*power*(.85+.15*sin(TIME*4.+UV.x*20.));
}
