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
uniform float snow = 0.; uniform float autumn = 0.; // saison
uniform float leafy = 0.; uniform float wither = 0.; // feuillage, et feuillage caduc
varying float height; varying vec3 spot; varying vec3 sky; varying float own;
float hash(vec3 p){ p=fract(p*vec3(.1031,.1030,.0973)); p+=dot(p,p.yxz+33.33); return fract((p.x+p.y)*p.z); }
float noise(vec3 p){
	vec3 i=floor(p),f=fract(p); f=f*f*(3.-2.*f);
	return mix(mix(mix(hash(i),hash(i+vec3(1.,0.,0.)),f.x),mix(hash(i+vec3(0.,1.,0.)),hash(i+vec3(1.,1.,0.)),f.x),f.y),mix(mix(hash(i+vec3(0.,0.,1.)),hash(i+vec3(1.,0.,1.)),f.x),mix(hash(i+vec3(0.,1.,1.)),hash(i+vec3(1.,1.,1.)),f.x),f.y),f.z);
}
void vertex(){
	vec3 w=(MODEL_MATRIX*vec4(0.,0.,0.,1.)).xyz;
	height=VERTEX.y; spot=VERTEX; sky=normalize((MODEL_MATRIX*vec4(NORMAL,0.)).xyz); own=hash(floor(w*3.)+.5);
	VERTEX.x+=sin(TIME*speed+w.x*.37+w.z*.51+VERTEX.y*.7)*sway*UV2.y;
	VERTEX.z+=cos(TIME*speed*.8+w.z*.43+VERTEX.y*.5)*sway*.7*UV2.y;
}
void fragment(){
	if(height>top*build+.02) discard;
	if(dot(NORMAL,VIEW)<0.) NORMAL=-NORMAL;
	vec3 c=pow(COLOR.rgb,vec3(2.2));
	if(COLOR.a>.1 && COLOR.a<.4) c*=tint.rgb;
	if(leafy>.5 && c.g>c.b*1.2 && c.g>c.r){
		// Feuilles serrées : un grain qui s’efface avec la distance, et une teinte propre à chaque arbre.
		float f=1.-smoothstep(.12,.7,length(fwidth(spot))*5.),n=noise(spot*5.); c*=mix(1.,.62+.76*n,f*.8)*(.86+.28*own); c=mix(c,c*vec3(1.25,1.08,.7),own*.35);
		if(wither>.5) c=mix(c,vec3(dot(c,vec3(.5,.8,.2)))*mix(vec3(1.7,.62,.10),vec3(1.5,1.05,.16),own),autumn*(.55+.45*own));
	}
	if(snow>.01) c=mix(c,vec3(.80,.86,.93),snow*smoothstep(.25,.62,sky.y+.25*noise(spot*3.)-.1)*(COLOR.a>.4&&COLOR.a<.6?0.:1.));
	ALBEDO=c; ROUGHNESS=.85; SPECULAR=.2;
	if(COLOR.a>.4 && COLOR.a<.6) EMISSION=c*2.2;
	if(ghost>.5){ ALBEDO=mix(vec3(.2,.9,.6),vec3(1.,.2,.15),bad); EMISSION=ALBEDO*.5; if(mod(floor(FRAGCOORD.x)+floor(FRAGCOORD.y),2.)<1.) discard; }
}
