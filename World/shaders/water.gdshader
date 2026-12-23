shader_type spatial;
render_mode cull_disabled,depth_draw_never;
varying float deep; varying vec3 w;
uniform float fade = 1.;
uniform float cap = 0.; // en altitude, la nappe locale se fond dans le globe
float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f);
	return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y); }
float waves(vec2 p){ return noise(p*.35+TIME*.25)+.5*noise(p*.9-TIME*.35)+.25*noise(p*2.3+TIME*.6); }
void vertex(){ deep=UV.x; w=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; VERTEX.y+=sin(TIME*.7+w.x*.05)*.12*smoothstep(0.,2.,UV.x); }
void fragment(){
	float e=.35; float a=waves(w.xz);
	vec3 n=normalize(vec3(a-waves(w.xz+vec2(e,0.)),1.6,a-waves(w.xz+vec2(0.,e))));
	n=normalize(mix(n,vec3(0.,1.,0.),smoothstep(50.,420.,length(VERTEX))*.93));
	bool below=!FRONT_FACING;
	NORMAL=normalize((VIEW_MATRIX*vec4(below?-n:n,0.)).xyz);
	if(dot(NORMAL,VIEW)<0.) NORMAL=-NORMAL;
	float facing=clamp(dot(NORMAL,VIEW),0.,1.);
	vec3 shallow=vec3(.10,.55,.50),dark=vec3(.01,.13,.24);
	vec3 c=mix(shallow,dark,smoothstep(.3,14.,deep));
	float foam=smoothstep(.55,.0,deep+sin(TIME*.9+w.x*.12+w.z*.1)*.16-.12)*smoothstep(.45,.75,noise(w.xz*2.2+TIME*.3)+.25);
	ALBEDO=mix(c,vec3(.95),foam);
	ROUGHNESS=.12; SPECULAR=.6; METALLIC=.0;
	ALPHA=mix(clamp(.42+smoothstep(0.,7.,deep)*.42+(1.-facing)*.25,0.,.94),.95,foam)*fade;
	if(below){ ALBEDO=vec3(.35,.8,.78); EMISSION=vec3(.12,.42,.42)*(.4+a*.5); ALPHA=.55; }
	ALPHA*=1.-cap*smoothstep(420.,900.,length(w.xz-vec2(0.,-200.)));
	if(!below) EMISSION=vec3(.25,.45,.55)*pow(1.-facing,3.)*.35;
}
