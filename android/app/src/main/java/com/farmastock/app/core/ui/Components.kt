package com.farmastock.app.core.ui

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.input.VisualTransformation
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.farmastock.app.core.state.FarmaStore

val Verde = Color(0xFF076B60)
val Fondo = Color(0xFFF3F7F4)
val Rojo = Color(0xFFB3261E)

@Composable fun SectionTitle(title: String, subtitle: String? = null) {
    Text(title, fontSize=25.sp, fontWeight=FontWeight.Bold)
    if (subtitle != null) Text(subtitle, color=Color.DarkGray, fontSize=13.sp)
}
@Composable fun Empty(message: String) {
    Text(message, color=Color.DarkGray, modifier=Modifier.padding(vertical=20.dp))
}
@Composable fun Panel(content: @Composable ColumnScope.() -> Unit) {
    Card(modifier=Modifier.fillMaxWidth(), colors=CardDefaults.cardColors(containerColor=Color.White),
        elevation=CardDefaults.cardElevation(1.dp)) {
        Column(Modifier.padding(14.dp), verticalArrangement=Arrangement.spacedBy(7.dp), content=content)
    }
}

data class Option(val value: String, val label: String)
data class Field(val key: String,val label: String,val default: String="",val required: Boolean=true,
                 val numeric: Boolean=false,val secret: Boolean=false,val options: List<Option>?=null)
@Composable fun FormDialog(
    title: String, fields: List<Field>, store: FarmaStore,
    onClose: () -> Unit, onSave: (Map<String,String>) -> Unit
) {
    val values = remember(fields) { mutableStateMapOf<String,String>().apply { fields.forEach { put(it.key,it.default) } } }
    var validation by remember { mutableStateOf("") }
    AlertDialog(
        onDismissRequest={ if (!store.busy) onClose() },
        title={ Text(title) },
        text={
            Column(Modifier.heightIn(max=480.dp).verticalScroll(rememberScrollState()),
                verticalArrangement=Arrangement.spacedBy(10.dp)) {
                fields.forEach { f ->
                    val value=values[f.key].orEmpty()
                    if(f.options!=null) {
                        SelectField(f.label,value,f.options,!store.busy){ values[f.key]=it }
                    } else {
                        OutlinedTextField(value=value,onValueChange={ values[f.key]=it }, label={Text(f.label)},
                            enabled=!store.busy, modifier=Modifier.fillMaxWidth(), singleLine=true,
                            visualTransformation=if(f.secret) PasswordVisualTransformation() else VisualTransformation.None,
                            keyboardOptions=KeyboardOptions(keyboardType=when {
                                f.secret -> KeyboardType.Password
                                f.numeric -> KeyboardType.Number
                                else -> KeyboardType.Text
                            }))
                    }
                }
                if(validation.isNotBlank()) Text(validation,color=Rojo)
                if(store.error.isNotBlank()) Text(store.error,color=Rojo,fontSize=13.sp)
            }
        },
        confirmButton={
            Button(enabled=!store.busy,onClick={
                val invalid=fields.firstOrNull{ f ->
                    val v=values[f.key].orEmpty()
                    (f.required && v.isBlank()) || (f.numeric && v.isNotBlank() && v.toIntOrNull()==null)
                }
                if(invalid!=null) validation="Revisa: ${invalid.label}"
                else { validation=""; onSave(values.toMap()) }
            }) { Text(if(store.busy) "Guardando…" else "Guardar") }
        },
        dismissButton={TextButton(onClick=onClose,enabled=!store.busy){Text("Cancelar")}}
    )
}
@Composable fun SelectField(label:String,value:String,options:List<Option>,enabled:Boolean=true,onChange:(String)->Unit) {
    var expanded by remember { mutableStateOf(false) }
    Column {
        Text(label,fontSize=12.sp,color=Color.DarkGray)
        Box {
            OutlinedButton(onClick={expanded=true},enabled=enabled&&options.isNotEmpty(),modifier=Modifier.fillMaxWidth()) {
                Text(options.firstOrNull{it.value==value}?.label ?: if(options.isEmpty()) "No hay opciones" else "Seleccionar")
            }
            DropdownMenu(expanded=expanded,onDismissRequest={expanded=false}) {
                options.forEach{op->DropdownMenuItem(text={Text(op.label)},onClick={onChange(op.value);expanded=false})}
            }
        }
    }
}
