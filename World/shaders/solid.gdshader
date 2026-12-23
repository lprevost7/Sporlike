shader_type spatial;
render_mode cull_disabled;
// Décor modelé par le code : la couleur vient des sommets, l’alpha .5 marque une source lumineuse.
uniform float sway = 0.;
uniform float speed = 1.4;
uniform float build = 1.;    // construction progressive
uniform float top = 4.;
uniform vec4 tint : source_color = vec4(1.);
uniform float ghost = 0.;
uniform float bad = 0.;
varying float height;
void vertex(){
	vec3 w=(MODEL_MATRIX*vec4(0.,0.,0.,1.)).xyz;
	height=VERTEX.y;
	VERTEX.x+=sin(TIME*speed+w.x*.37+w.z*.51+VERTEX.y*.7)*sway*UV2.y;
	VERTEX.z+=cos(TIME*speed*.8+w.z*.43+VERTEX.y*.5)*sway*.7*UV2.y;
}
void fragment(){
	if(height>top*build+.02) discard;
	if(dot(NORMAL,VIEW)<0.) NORMAL=-NORMAL;
	vec3 c=pow(COLOR.rgb,vec3(2.2));
	if(COLOR.a>.1 && COLOR.a<.4) c*=tint.rgb;
	ALBEDO=c; ROUGHNESS=.85; SPECULAR=.2;
	if(COLOR.a>.4 && COLOR.a<.6) EMISSION=c*2.2;
	if(ghost>.5){ ALBEDO=mix(vec3(.2,.9,.6),vec3(1.,.2,.15),bad); EMISSION=ALBEDO*.5; if(mod(floor(FRAGCOORD.x)+floor(FRAGCOORD.y),2.)<1.) discard; }
}
