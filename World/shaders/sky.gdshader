shader_type sky;
uniform float height = 0.;   // 0 au sol, 1 dans l’espace
uniform float day = 1.;
uniform float under = 0.;
uniform float cloud = 0.; uniform float blood = 0.;
uniform vec3 water = vec3(.02,.3,.35);
uniform vec3 sun = vec3(0.,1.,0.);
float hash(vec3 p){ return fract(sin(dot(p,vec3(12.98,78.23,37.71)))*43758.5453); }
float noise(vec3 p){ vec3 i=floor(p),f=fract(p); f=f*f*(3.-2.*f);
	return mix(mix(mix(hash(i),hash(i+vec3(1,0,0)),f.x),mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x),f.y),
	mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x),mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x),f.y),f.z); }
void sky(){
	vec3 d=EYEDIR; float y=d.y;
	float s=max(dot(d,sun),0.);
	float dusk=smoothstep(.35,.0,abs(sun.y-.05));
	vec3 zenith=mix(vec3(.01,.02,.07),vec3(.09,.32,.72),day);
	vec3 horizon=mix(vec3(.03,.06,.14),vec3(.58,.80,.90),day);
	horizon=mix(horizon,vec3(1.,.48,.22),dusk*.75*(.35+.65*s));
	vec3 c=mix(horizon,zenith,pow(clamp(y,0.,1.),.55));
	c=mix(c,horizon*.8,smoothstep(0.,-.2,y));
	float cl=noise(vec3(d.xz/max(y+.12,.05)*1.7,TIME*.02))*.6+noise(vec3(d.xz/max(y+.12,.05)*4.2,TIME*.03))*.4;
	c=mix(c,mix(vec3(.08,.1,.17),vec3(1.),day)*(1.-dusk*.2),smoothstep(.52-cloud*.42,.78-cloud*.34,cl)*smoothstep(.02,.25,y)*.75);
	c=mix(c,c*vec3(.55,.6,.68),cloud*.6); c=mix(c,vec3(.32,.03,.05)+vec3(.5,.08,.05)*smoothstep(.985,.988,dot(d,normalize(vec3(-.4,.45,-.6)))),blood*(1.-day)*.85);
	vec3 q=d*170.; vec3 i=floor(q); float r=hash(i);
	float star=step(.9925,r)*smoothstep(.45,.08,length(fract(q)-.5))*(.4+.6*hash(i+3.));
	float neb=pow(noise(d*2.6+3.),2.)*noise(d*6.);
	vec3 space=vec3(.006,.008,.02)+vec3(.30,.10,.42)*neb*.5+vec3(.05,.22,.40)*pow(noise(d*3.7+9.),3.)*.5+vec3(1.,.95,.88)*star*1.5;
	c+=vec3(.9,.95,1.)*star*(1.-day)*.8*smoothstep(-.02,.2,y);
	c=mix(c,space,height);
	c+=vec3(1.,.86,.6)*(smoothstep(.9992,.9996,s)*3.+pow(s,350.)*.9+pow(s,12.)*.12*(1.-height*.7));
	vec3 sea=water*(.55+.75*smoothstep(-.5,1.,y))+vec3(.25,.5,.45)*pow(max(y,0.),5.)*day;
	COLOR=mix(c,sea,under);
}
