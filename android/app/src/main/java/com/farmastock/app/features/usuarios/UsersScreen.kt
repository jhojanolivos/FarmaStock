package com.farmastock.app.features.usuarios

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.farmastock.app.core.network.*
import com.farmastock.app.core.state.FarmaStore
import com.farmastock.app.core.ui.*
import org.json.JSONObject

@Composable fun UsersScreen(store:FarmaStore){
    val scope=rememberCoroutineScope()
    var creating by remember{mutableStateOf(false)}
    var selected by remember{mutableStateOf<JSONObject?>(null)}
    var search by remember{mutableStateOf("")}
    val users=store.users.filter{it.str("nombre").contains(search,true)||it.str("correo").contains(search,true)}
    if(!store.admin){Empty("Acceso reservado a administración.");return}
    Column(Modifier.fillMaxSize(),verticalArrangement=Arrangement.spacedBy(12.dp)){
        SectionTitle("Usuarios")
        OutlinedTextField(search,{search=it},label={Text("Buscar usuario")},singleLine=true,modifier=Modifier.fillMaxWidth())
        Button(onClick={store.error="";creating=true},enabled=!store.busy){Text("Nuevo usuario")}
        if(users.isEmpty())Empty("No hay usuarios.")
        LazyColumn(Modifier.weight(1f),verticalArrangement=Arrangement.spacedBy(9.dp)){
            items(users,key={it.num("id")}){p->Panel{
                Text(p.str("nombre"),fontWeight=FontWeight.Bold)
                Text(p.str("correo"));Text("Rol: ${p.str("rol")}")
                Text(if(p.active())"Activo" else "Inactivo",color=if(p.active())Verde else Rojo)
                if(p.num("id")!=store.user?.num("id"))TextButton(onClick={selected=p;store.error=""},enabled=!store.busy){Text(if(p.active())"Inactivar" else "Activar")}
            }}
        }
    }
    if(creating)FormDialog("Nuevo usuario",listOf(
        Field("nombre","Nombre"),Field("correo","Correo"),Field("password","Contraseña (mín. 12 caracteres)",secret=true),
        Field("rol_id","Rol",options=store.roles.map{Option(it.num("id").toString(),it.str("nombre"))})
    ),store,{creating=false;store.error=""}){v->
        store.run(scope){store.mutate("POST","/usuarios",json("nombre" to v["nombre"]!!,"correo" to v["correo"]!!,"password" to v["password"]!!,"rol_id" to v["rol_id"]!!.toInt())){creating=false}}
    }
    selected?.let{p->AlertDialog(onDismissRequest={if(!store.busy)selected=null},
        title={Text(if(p.active())"Inactivar usuario" else "Activar usuario")},
        text={Text("¿Cambiar el estado de ${p.str("nombre")}?")},
        confirmButton={Button(onClick={store.run(scope){store.mutate("PATCH","/usuarios/${p.num("id")}/estado",json("activo" to !p.active())){selected=null}}},enabled=!store.busy){Text("Confirmar")}},
        dismissButton={TextButton(onClick={selected=null},enabled=!store.busy){Text("Cancelar")}})}
}
